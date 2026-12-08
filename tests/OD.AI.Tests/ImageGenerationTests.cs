using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Exercises the OpenAI Images contract using a synthetic transport and raster fixtures.</summary>
public sealed class ImageGenerationTests
{
    private const string Prompt = "A blue square on a white background.";
    private static readonly ChatTarget Target = new(ChatProvider.OpenAi, "gpt-image-2.6-flare")
    {
        Authentication = ChatAuthentication.ApiKey,
        CredentialReference = "test-openai-key"
    };

    [Theory]
    [InlineData(ImageGenerationSize.Square, ImageOutputFormat.Png, "1024x1024", "png")]
    [InlineData(ImageGenerationSize.Portrait, ImageOutputFormat.Jpeg, "1024x1536", "jpeg")]
    [InlineData(ImageGenerationSize.Landscape, ImageOutputFormat.WebP, "1536x1024", "webp")]
    public async Task Generates_buffered_image_with_requested_size_and_format(
        ImageGenerationSize size, ImageOutputFormat format, string dimensions, string encoding)
    {
        byte[] expected = ReadFixture(encoding);
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(ImageResponse(expected, encoding, dimensions))) };
        int keyResolutions = 0;
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) =>
            {
                Interlocked.Increment(ref keyResolutions);
                return TestKey(reference);
            }
        });
        Assert.Equal(CapabilityStatus.Supported, (await context.GetImageGenerationCapabilityAsync(Target)).Status);
        GeneratedImage result;
        await using (var client = await context.CreateImageGenerationClientAsync(Target))
        {
            Assert.Empty(server.Requests);
            Assert.Equal(0, keyResolutions);
            result = size == ImageGenerationSize.Square && format == ImageOutputFormat.Png
                ? await client.GenerateAsync(Prompt)
                : await client.GenerateAsync(Prompt, size, format);
        }

        Assert.Equal("image/" + encoding, result.MediaType);
        Assert.Equal(expected, result.Bytes.ToArray());
        Assert.Equal(1, keyResolutions);
        Assert.Single(server.Disposals);
        var request = Assert.Single(server.Requests);
        Assert.Equal("https://api.openai.com/v1/images/generations", request.Uri.AbsoluteUri);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("Bearer test-openai-key", request.Authorization);
        JsonElement body = request.Json();
        Assert.Equal(Target.Model, body.GetProperty("model").GetString());
        Assert.Equal(Prompt, body.GetProperty("prompt").GetString());
        Assert.Equal(dimensions, body.GetProperty("size").GetString());
        Assert.Equal(encoding, body.GetProperty("output_format").GetString());
        Assert.Equal(1, body.GetProperty("n").GetInt32());
        Assert.False(body.TryGetProperty("response_format", out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task Image_limit_counts_the_json_body_with_its_base64_data(int bytesOverLimit)
    {
        byte[] image = ReadFixture("png");
        string payload = ImageResponse(image);
        using var body = new PausedStream(payload, "");
        body.Continue.SetResult();
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(body)) };
        await using var context = await server.OpenAsync(new OdAiOptions
        {
            CredentialResolver = (reference, _) => TestKey(reference),
            MaxResponseBytes = System.Text.Encoding.UTF8.GetByteCount(payload) - bytesOverLimit
        });
        await using var client = await context.CreateImageGenerationClientAsync(Target);

        if (bytesOverLimit == 0)
        {
            Assert.Equal(image, (await client.GenerateAsync(Prompt)).Bytes.ToArray());
        }
        else
        {
            var error = await Assert.ThrowsAsync<OdAiException>(() => client.GenerateAsync(Prompt));
            Assert.Equal(OdAiErrorKind.InvalidResponse, error.Kind);
            Assert.Contains("size limit", error.Message);
        }
    }

    [Fact]
    public async Task Memory_and_persisted_aliases_resolve_separate_credentials()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("odai-image-");
        string storePath = Path.Combine(directory.FullName, "profiles.json");
        try
        {
            byte[] image = ReadFixture("png");
            var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(ImageResponse(image))) };
            var options = new OdAiOptions
            {
                CredentialResolver = (reference, _) => TestKey(reference),
                ProfileStore = new JsonChatProfileStore(storePath)
            };
            await using (var writer = await server.OpenAsync(options))
                await writer.SaveProfileAsync("image", Target with { CredentialReference = "stored-key" });
            await using var context = await server.OpenAsync(options);
            await context.SetMemoryProfileAsync("image", Target with { CredentialReference = "memory-key" });
            await using var memory = await context.CreateImageGenerationClientAsync("image");
            await using var stored = await context.CreateImageGenerationClientFromStoreAsync("image");
            Assert.Empty(server.Requests);
            _ = await memory.GenerateAsync(Prompt);
            _ = await stored.GenerateAsync(Prompt);
            Assert.Equal(new[] { "Bearer memory-key", "Bearer stored-key" }, server.Requests.Select(request => request.Authorization));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Rejects_unqualified_targets_and_invalid_input_without_sending_requests()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new() { CredentialResolver = (_, _) => throw new InvalidOperationException() });
        ChatTarget wrongModel = Target with { Model = "gpt-image-1.5" };
        ChatTarget otherProvider = new(ChatProvider.Ollama, Target.Model);
        foreach (ChatTarget target in new[] { wrongModel, otherProvider })
        {
            Assert.Equal(CapabilityStatus.Unsupported, (await context.GetImageGenerationCapabilityAsync(target)).Status);
            Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
                (await Assert.ThrowsAsync<OdAiException>(() => context.CreateImageGenerationClientAsync(target))).Kind);
        }

        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateImageGenerationClientAsync(
                Target with { Endpoint = new Uri("https://example.test/v1/") }))).Kind);

        await using var client = await context.CreateImageGenerationClientAsync(Target);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration, (await Assert.ThrowsAsync<OdAiException>(() => client.GenerateAsync(" "))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration, (await Assert.ThrowsAsync<OdAiException>(() => client.GenerateAsync(new string('a', 32_001)))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => client.GenerateAsync(Prompt, (ImageGenerationSize)99))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => client.GenerateAsync(Prompt, format: (ImageOutputFormat)99))).Kind);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("""{"data":[]}""")]
    [InlineData("""{"data":[{},{}]}""")]
    [InlineData("""{"data":[{"url":"https://example.test/a.png"}]}""")]
    [InlineData("""{"data":[{"b64_json":"?invalid"}]}""")]
    [InlineData("""{"data":[{"b64_json":""}]}""")]
    public async Task Rejects_invalid_response_without_retry(string body)
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(body)) };
        await using var context = await server.OpenAsync(new() { CredentialResolver = (reference, _) => TestKey(reference) });
        await using var client = await context.CreateImageGenerationClientAsync(Target);
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => client.GenerateAsync(Prompt))).Kind);
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Rejects_wrong_encoding_or_inconsistent_metadata()
    {
        await Rejects_invalid_response_without_retry(ImageResponse(ReadFixture("jpeg")));
        await Rejects_invalid_response_without_retry(ImageResponse(ReadFixture("png"), "jpeg"));
        await Rejects_invalid_response_without_retry(ImageResponse(ReadFixture("png"), "png", "1024x1536"));
    }

    [Fact]
    public async Task Classifies_provider_errors_without_exposing_response_content()
    {
        var server = new TestServer
        {
            Reply = (_, _) => Task.FromResult(TestServer.Json(
                """{"error":{"code":"insufficient_quota","message":"private provider details"}}""", HttpStatusCode.TooManyRequests))
        };
        await using var context = await server.OpenAsync(new() { CredentialResolver = (reference, _) => TestKey(reference) });
        await using var client = await context.CreateImageGenerationClientAsync(Target);
        var error = await Assert.ThrowsAsync<OdAiException>(() => client.GenerateAsync(Prompt));
        Assert.Equal(OdAiErrorKind.QuotaExceeded, error.Kind);
        Assert.Equal(HttpStatusCode.TooManyRequests, error.StatusCode);
        Assert.DoesNotContain("private provider details", error.Message, StringComparison.Ordinal);
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cancellation_interrupts_response_read_and_reports_diagnostics(bool disposeClient)
    {
        var events = new ConcurrentQueue<OdAiEvent>();
        using var response = new PausedStream("{", "");
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(response)) };
        await using (var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) => TestKey(reference),
            EventSink = (value, _) =>
            {
                events.Enqueue(value);
                return ValueTask.CompletedTask;
            }
        }))
        {
            await using var client = await context.CreateImageGenerationClientAsync(Target);
            using var cancellation = new CancellationTokenSource();
            Task<GeneratedImage> result = client.GenerateAsync(Prompt, cancellationToken: cancellation.Token);
            await response.Reading.Task.WaitAsync(TimeSpan.FromSeconds(5));
            if (disposeClient)
                await client.DisposeAsync();
            else
                await cancellation.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result);
            Assert.True(response.CancellationObserved.Task.IsCompletedSuccessfully);
        }

        OdAiEvent[] generation = events.Where(value => value.Operation == OdAiOperation.GenerateImage).ToArray();
        Assert.Equal(new[] { OdAiStage.Started, OdAiStage.Cancelled }, generation.Select(value => value.Stage));
        Assert.Equal(generation[0].OperationId, generation[1].OperationId);
        Assert.Equal(OdAiErrorKind.Cancelled, generation[1].Error);
    }

    private static string ImageResponse(byte[] image, string? encoding = null, string? dimensions = null) =>
        JsonSerializer.Serialize(new
        {
            data = new[] { new { b64_json = Convert.ToBase64String(image) } },
            output_format = encoding,
            size = dimensions
        }, new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });

    private static byte[] ReadFixture(string encoding)
    {
        using Stream input = typeof(ImageGenerationTests).Assembly.GetManifestResourceStream($"OD.AI.Tests.ImageFixtures.image.{encoding}")!;
        using var output = new MemoryStream();
        input.CopyTo(output);
        return output.ToArray();
    }

    private static ValueTask<OdAiCredential?> TestKey(string reference) =>
        ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, reference));
}
