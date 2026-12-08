using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Qualifies text embedding contracts against controlled provider responses.</summary>
public sealed class EmbeddingTests
{
    private static readonly EmbeddingTarget Ollama = new(ChatProvider.Ollama, "local-embed");
    private static readonly EmbeddingTarget OpenAi = new(ChatProvider.OpenAi, "text-embedding-3-small")
    {
        Authentication = ChatAuthentication.ApiKey,
        CredentialReference = "fixture-key"
    };
    private static readonly EmbeddingTarget Compatible = new(ChatProvider.OpenAiCompatible, "compatible-embed")
    {
        Endpoint = new("https://models.example/custom/v1/")
    };
    private static readonly string[] Inputs = ["fixture first", "fixture second"];
    private const string OllamaBatch = """{"model":"local-embed","embeddings":[[1,2],[3,4]],"prompt_eval_count":6}""";
    private const string OpenAiBatch = """{"model":"text-embedding-3-small","data":[{"index":1,"embedding":[3,4,5]},{"index":0,"embedding":[0,1,2]}],"usage":{"prompt_tokens":4,"total_tokens":4}}""";

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task Json_embedding_response_is_bounded_at_the_configured_size(int bytesOverLimit)
    {
        using var body = new PausedStream(OllamaBatch, "");
        body.Continue.SetResult();
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(body)) };
        await using var context = await server.OpenAsync(new OdAiOptions
        {
            MaxResponseBytes = System.Text.Encoding.UTF8.GetByteCount(OllamaBatch) - bytesOverLimit
        });
        var generator = await context.CreateEmbeddingGeneratorAsync(Ollama);
        await using var owner = (IAsyncDisposable)generator;

        if (bytesOverLimit == 0)
        {
            Assert.Equal(2, (await generator.GenerateAsync(Inputs)).Count);
        }
        else
        {
            var error = await Assert.ThrowsAsync<OdAiException>(() => generator.GenerateAsync(Inputs));
            Assert.Equal(OdAiErrorKind.InvalidResponse, error.Kind);
            Assert.Contains("size limit", error.Message);
        }
    }

    [Fact]
    public async Task Distinct_generators_keep_their_routes_models_and_dimensions_in_parallel()
    {
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(TestServer.Json(request.Uri.Host == "api.openai.com" ? OpenAiBatch : OllamaBatch))
        };
        int resolutions = 0;
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) =>
            {
                Assert.Equal("fixture-key", reference);
                Interlocked.Increment(ref resolutions);
                return ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, "synthetic-api-key"));
            }
        });

        using var local = await context.CreateEmbeddingGeneratorAsync(Ollama with { Dimensions = 2 });
        using var cloud = await context.CreateEmbeddingGeneratorAsync(OpenAi with { Dimensions = 2 });
        Assert.Empty(server.Requests);
        Assert.Equal(0, resolutions);
        Assert.Same(local, local.GetService(typeof(IEmbeddingGenerator<string, Embedding<float>>)));

        EmbeddingGeneratorMetadata localMetadata = Assert.IsType<EmbeddingGeneratorMetadata>(local.GetService(typeof(EmbeddingGeneratorMetadata)));
        EmbeddingGeneratorMetadata cloudMetadata = Assert.IsType<EmbeddingGeneratorMetadata>(cloud.GetService(typeof(EmbeddingGeneratorMetadata)));
        Assert.Equal(Ollama.Model, localMetadata.DefaultModelId);
        Assert.Equal(OpenAi.Model, cloudMetadata.DefaultModelId);
        Assert.Equal(2, cloudMetadata.DefaultModelDimensions);
        Task<GeneratedEmbeddings<Embedding<float>>> localRun = local.GenerateAsync(Inputs);
        Task<GeneratedEmbeddings<Embedding<float>>> cloudRun = cloud.GenerateAsync(Inputs, new() { Dimensions = 3 });
        await Task.WhenAll(localRun, cloudRun);

        var localVectors = await localRun;
        var cloudVectors = await cloudRun;
        Assert.Equal(new float[] { 1, 2 }, localVectors[0].Vector.ToArray());
        Assert.Equal(new float[] { 3, 4 }, localVectors[1].Vector.ToArray());
        Assert.Equal(new float[] { 0, 1, 2 }, cloudVectors[0].Vector.ToArray());
        Assert.Equal(new float[] { 3, 4, 5 }, cloudVectors[1].Vector.ToArray());
        Assert.All(localVectors, vector => { Assert.Equal(Ollama.Model, vector.ModelId); Assert.Equal(2, vector.Dimensions); });
        Assert.All(cloudVectors, vector => { Assert.Equal(OpenAi.Model, vector.ModelId); Assert.Equal(3, vector.Dimensions); });
        Assert.Equal(6, localVectors.Usage!.InputTokenCount);
        Assert.Equal(4, cloudVectors.Usage!.TotalTokenCount);
        Assert.Equal(1, resolutions);

        var localRequest = Assert.Single(server.Requests, request => request.Uri.Host == "127.0.0.1");
        Assert.Equal("/api/embed", localRequest.Uri.AbsolutePath);
        Assert.Null(localRequest.Authorization);
        var localBody = localRequest.Json();
        Assert.Equal(Inputs, localBody.GetProperty("input").EnumerateArray().Select(item => item.GetString()));
        Assert.Equal(2, localBody.GetProperty("dimensions").GetInt32());
        Assert.False(localBody.GetProperty("truncate").GetBoolean());
        Assert.False(localBody.TryGetProperty("keep_alive", out _));
        var cloudRequest = Assert.Single(server.Requests, request => request.Uri.Host == "api.openai.com");
        Assert.Equal("/v1/embeddings", cloudRequest.Uri.AbsolutePath);
        Assert.Equal("Bearer synthetic-api-key", cloudRequest.Authorization);
        var cloudBody = cloudRequest.Json();
        Assert.Equal(Inputs, cloudBody.GetProperty("input").EnumerateArray().Select(item => item.GetString()));
        Assert.Equal(3, cloudBody.GetProperty("dimensions").GetInt32());
        Assert.Equal("float", cloudBody.GetProperty("encoding_format").GetString());
        Assert.False(cloudBody.TryGetProperty("truncate", out _));
    }

    [Fact]
    public async Task Capabilities_and_empty_or_invalid_inputs_leave_the_transport_idle()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        Assert.Equal(CapabilityStatus.Supported, (await context.GetEmbeddingCapabilityAsync(Ollama)).Status);
        Assert.Equal(CapabilityStatus.Supported, (await context.GetEmbeddingCapabilityAsync(OpenAi)).Status);
        Assert.Equal(CapabilityStatus.Unknown, (await context.GetEmbeddingCapabilityAsync(Compatible)).Status);
        EmbeddingTarget account = new(ChatProvider.ChatGptAccount, "fixture");
        Assert.Equal(CapabilityStatus.Unsupported, (await context.GetEmbeddingCapabilityAsync(account)).Status);
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateEmbeddingGeneratorAsync(account))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => OdAi.CreateEmbeddingGeneratorAsync(OpenAi))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateEmbeddingGeneratorAsync(Ollama with { Dimensions = 0 }))).Kind);

        using var generator = await context.CreateEmbeddingGeneratorAsync(Ollama);
        Assert.Empty(await generator.GenerateAsync([]));
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => generator.GenerateAsync(null!))).Kind);
        foreach (EmbeddingGenerationOptions options in new EmbeddingGenerationOptions[]
                 { new() { ModelId = "another" }, new() { AdditionalProperties = new() { ["truncate"] = true } } })
        {
            Assert.Equal(OdAiErrorKind.InvalidConfiguration,
                (await Assert.ThrowsAsync<OdAiException>(() => generator.GenerateAsync(Inputs, options))).Kind);
        }
        await Assert.ThrowsAsync<OdAiException>(() => generator.GenerateAsync(["valid", " "]));
        await Assert.ThrowsAsync<OdAiException>(() => generator.GenerateAsync([null!]));
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Missing_embedding_target_reports_invalid_configuration()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();

        foreach (Func<Task> operation in new Func<Task>[]
        {
            () => OdAi.CreateEmbeddingGeneratorAsync(null!),
            () => context.CreateEmbeddingGeneratorAsync(null!),
            () => context.GetEmbeddingCapabilityAsync(null!)
        })
        {
            var error = await Assert.ThrowsAsync<OdAiException>(operation);
            Assert.Equal(OdAiErrorKind.InvalidConfiguration, error.Kind);
        }

        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData(ChatAuthentication.None, null)]
    [InlineData(ChatAuthentication.ApiKey, "fixture-key")]
    public async Task Claude_embeddings_are_rejected_before_target_resolution(
        ChatAuthentication authentication, string? credentialReference)
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (_, _) => throw new InvalidOperationException("Claude embeddings must not resolve a key.")
        });
        var target = new EmbeddingTarget(ChatProvider.Claude, "claude-sonnet-5-5")
        {
            Authentication = authentication,
            CredentialReference = credentialReference
        };

        Assert.Equal(CapabilityStatus.Unsupported, (await context.GetEmbeddingCapabilityAsync(target)).Status);
        var error = await Assert.ThrowsAsync<OdAiException>(() => context.CreateEmbeddingGeneratorAsync(target));
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported, error.Kind);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Documented_OpenAi_input_and_dimension_limits_are_rejected_locally()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (_, _) => throw new InvalidOperationException("The invalid request must not resolve a key.")
        });
        EmbeddingTarget legacy = OpenAi with { Model = "text-embedding-ada-002" };
        Assert.Equal(OdAiErrorKind.InvalidConfiguration, (await Assert.ThrowsAsync<OdAiException>(() =>
            context.CreateEmbeddingGeneratorAsync(legacy with { Dimensions = 2 }))).Kind);
        using var legacyGenerator = await context.CreateEmbeddingGeneratorAsync(legacy);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration, (await Assert.ThrowsAsync<OdAiException>(() =>
            legacyGenerator.GenerateAsync(Inputs, new() { Dimensions = 2 }))).Kind);
        using var generator = await context.CreateEmbeddingGeneratorAsync(OpenAi);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration, (await Assert.ThrowsAsync<OdAiException>(() =>
            generator.GenerateAsync(Enumerable.Repeat("synthetic text", 2049)))).Kind);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData(false,"""{"model":"local-embed","embeddings":[[1,2]]}""")]
    [InlineData(false,"""{"model":"local-embed","embeddings":[[1,2],[3,4],[5,6]]}""")]
    [InlineData(false,"""{"model":"local-embed","embeddings":[[1,2],[3]]}""")]
    [InlineData(false,"""{"model":"local-embed","embeddings":[[1,2],[3,1e999]]}""")]
    [InlineData(false,"""{"model":"local-embed","embeddings":[[],[]]}""")]
    [InlineData(true,"""{"model":"compatible-embed","data":[{"index":0,"embedding":[1,2]},{"index":0,"embedding":[3,4]}]}""")]
    [InlineData(true,"""{"model":"compatible-embed","data":[{"index":-1,"embedding":[1,2]},{"index":1,"embedding":[3,4]}]}""")]
    [InlineData(true,"""{"model":"compatible-embed","data":[{"index":0,"embedding":[1,2]},{"index":2,"embedding":[3,4]}]}""")]
    [InlineData(true,"""{"model":"compatible-embed","data":[{"embedding":[1,2]},{"index":1,"embedding":[3,4]}]}""")]
    [InlineData(true,"""{"model":"compatible-embed","data":[{"index":0,"embedding":"private fixture data"},{"index":1,"embedding":[3,4]}]}""")]
    [InlineData(true,"""{"model":"compatible-embed","data":[{"index":0,"embedding":[1]},{"index":1,"embedding":[3]}]}""")]
    public async Task Invalid_batches_fail_as_a_whole_without_leaking_response_data(bool compatible, string body)
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(body)) };
        await using var context = await server.OpenAsync();
        using var generator = await context.CreateEmbeddingGeneratorAsync((compatible ? Compatible : Ollama) with { Dimensions = 2 });
        var error = await Assert.ThrowsAsync<OdAiException>(() => generator.GenerateAsync(Inputs));
        Assert.Equal(OdAiErrorKind.InvalidResponse, error.Kind);
        Assert.DoesNotContain("private fixture data", error.ToString());
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Compatible_generation_preserves_the_explicit_base_and_never_falls_back()
    {
        var server = new TestServer();
        server.Reply = (_, _) => Task.FromResult(TestServer.Json("""{"data":[{"index":1,"embedding":[3,4]},{"index":0,"embedding":[1,2]}]}"""));
        await using var context = await server.OpenAsync();
        using var generator = await context.CreateEmbeddingGeneratorAsync(Compatible);
        var result = await generator.GenerateAsync(Inputs);
        Assert.Equal(Compatible.Model, result[0].ModelId);
        var request = Assert.Single(server.Requests);
        Assert.Equal(new Uri("https://models.example/custom/v1/embeddings"), request.Uri);
        Assert.Null(request.Authorization);

        server.Reply = (_, _) => Task.FromResult(TestServer.Json("route absent", HttpStatusCode.NotFound));
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() => generator.GenerateAsync(Inputs))).Kind);
        server.Reply = (_, _) => Task.FromResult(TestServer.Json("""{"error":{"code":"model_not_found","message":"private fixture"}}""", HttpStatusCode.NotFound));
        var absent = await Assert.ThrowsAsync<OdAiException>(() => generator.GenerateAsync(Inputs));
        Assert.Equal(OdAiErrorKind.ModelNotFound, absent.Kind);
        Assert.DoesNotContain("private fixture", absent.ToString());
        Assert.Equal(3, server.Requests.Count);
        Assert.All(server.Requests, sent => Assert.Equal(request.Uri, sent.Uri));
    }

    [Fact]
    public async Task Credential_and_destination_policies_also_apply_to_embeddings()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.AccountSession, "synthetic-secret"))
        });
        await Assert.ThrowsAsync<OdAiException>(() => context.CreateEmbeddingGeneratorAsync(OpenAi with { Endpoint = new("https://proxy.example/v1/") }));
        await Assert.ThrowsAsync<OdAiException>(() => context.CreateEmbeddingGeneratorAsync(Compatible with { Endpoint = new("https://key:secret@models.example/v1/") }));
        using var generator = await context.CreateEmbeddingGeneratorAsync(OpenAi);
        var error = await Assert.ThrowsAsync<OdAiException>(() => generator.GenerateAsync(Inputs));
        Assert.Equal(OdAiErrorKind.CredentialUnavailable, error.Kind);
        Assert.DoesNotContain("synthetic-secret", error.ToString());
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancellation_or_timeout_interrupts_response_read_and_diagnostics_contain_no_input(bool cancel)
    {
        var paused = new PausedStream("", "");
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(paused)) };
        var events = new ConcurrentQueue<OdAiEvent>();
        using var cancellation = new CancellationTokenSource();
        using var safety = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using (var context = await server.OpenAsync(new()
        {
            EventSink = (item, _) =>
            {
                events.Enqueue(item);
                return ValueTask.CompletedTask;
            }
        }))
        {
            var target = Ollama with { RequestTimeout = TimeSpan.FromSeconds(cancel ? 10 : 1) };
            var generator = await context.CreateEmbeddingGeneratorAsync(target);
            await using var owner = (IAsyncDisposable)generator;
            Task<GeneratedEmbeddings<Embedding<float>>> pending = generator.GenerateAsync(Inputs, cancellationToken: cancellation.Token);
            await paused.Reading.Task.WaitAsync(safety.Token);
            if (cancel)
            {
                cancellation.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(safety.Token));
            }
            else
            {
                var error = await Assert.ThrowsAsync<OdAiException>(() => pending.WaitAsync(safety.Token));
                Assert.Equal(OdAiErrorKind.Timeout, error.Kind);
            }
            await paused.CancellationObserved.Task.WaitAsync(safety.Token);
            generator.Dispose();
            await owner.DisposeAsync();
            Assert.Single(server.Disposals);
        }

        Assert.Single(server.Requests);
        Assert.Equal(new[] { OdAiStage.Started, cancel ? OdAiStage.Cancelled : OdAiStage.TimedOut },
            events.Where(item => item.Operation == OdAiOperation.GenerateEmbeddings).Select(item => item.Stage));
        Assert.DoesNotContain(Inputs[0], string.Join(' ', events));
    }
}
