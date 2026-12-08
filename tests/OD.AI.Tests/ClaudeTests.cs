using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Exercises the native Claude contract with synthetic transport, data, and credentials.</summary>
public sealed class ClaudeTests
{
    private const string Sonnet = "claude-sonnet-5-5";
    private const string Haiku = "claude-haiku-5-5";
    private const string Schema = """{"type":"object","properties":{"ok":{"type":"boolean"}},"required":["ok"],"additionalProperties":false}""";
    private static readonly ChatTarget Target = new(ChatProvider.Claude, Sonnet)
    {
        Authentication = ChatAuthentication.ApiKey,
        CredentialReference = "fixture-claude-key"
    };
    private static readonly string[] StreamEvents =
    [
        """{"type":"message_start","message":{"type":"message","id":"msg_stream","model":"claude-sonnet-5-5","role":"assistant","content":[],"stop_reason":null,"usage":{"input_tokens":2,"cache_read_input_tokens":3,"output_tokens":1}}}""",
        """{"type":"content_block_start","index":0,"content_block":{"type":"text","text":""}}""",
        """{"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"Hello"}}""",
        """{"type":"content_block_stop","index":0}""",
        """{"type":"message_delta","delta":{"stop_reason":"end_turn"},"usage":{"output_tokens":4}}""",
        """{"type":"message_stop"}"""
    ];

    [Fact]
    public async Task Catalogue_follows_cursors_with_the_same_native_endpoint_and_key()
    {
        int resolutions = 0;
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(TestServer.Json(request.Uri.Query.Length == 0
                ? """{"has_more":true,"last_id":"claude-sonnet-5-5","data":[{"id":"claude-sonnet-5-5","display_name":"Claude Sonnet 5.5"}]}"""
                : """{"has_more":false,"last_id":"claude-haiku-5-5","data":[{"id":"claude-haiku-5-5","display_name":"Claude Haiku 5.5"}]}"""))
        };
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) => { Interlocked.Increment(ref resolutions); return Key(reference); }
        });
        ModelCatalogue catalogue = await context.GetModelCatalogueAsync(Target);
        Assert.Equal(ModelCatalogueStatus.Available, catalogue.Status);
        Assert.Equal(new[] { Sonnet, Haiku }, catalogue.Models);
        Assert.Equal("Claude Haiku 5.5", catalogue.DisplayNames![Haiku]);
        Assert.Equal(1, resolutions);
        Assert.Equal(new[] { "", "?after_id=claude-sonnet-5-5" }, server.Requests.Select(request => request.Uri.Query));
        Assert.All(server.Requests, request =>
        {
            AssertNativeRequest(request, HttpMethod.Get, "/v1/models");
            Assert.Equal("fixture-claude-key", request.ApiKey);
        });
    }

    [Fact]
    public async Task Catalogue_rejects_pages_that_cannot_advance()
    {
        var server = new TestServer
        {
            Reply = (_, _) => Task.FromResult(TestServer.Json("""{"has_more":true,"last_id":"repeat","data":[{"id":"repeat"}]}"""))
        };
        await using var context = await OpenAsync(server);
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => context.GetModelCatalogueAsync(Target))).Kind);
        Assert.Equal(2, server.Requests.Count);
    }

    [Fact]
    public async Task Direct_and_persisted_targets_keep_model_and_key_isolated()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("odai-claude-");
        try
        {
            var store = new JsonChatProfileStore(Path.Combine(folder.FullName, "profiles.json"));
            var server = new TestServer { Reply = (request, _) => Task.FromResult(TestServer.Json(
                Message(request.Json().GetProperty("model").GetString()!, new { type = "text", text = "Hello" }))) };
            var options = new OdAiOptions { ProfileStore = store, CredentialResolver = (reference, _) => Key(reference) };
            await using (var writer = await server.OpenAsync(options))
                await writer.SaveProfileAsync("claude", Target with
                {
                    Model = Haiku,
                    CredentialReference = "persisted-key",
                    Defaults = new() { MaxOutputTokens = 512 }
                });

            await using var context = await server.OpenAsync(options);
            using IChatClient direct = await context.CreateChatClientAsync(Target);
            using IChatClient persisted = await context.CreateChatClientFromStoreAsync("claude");
            Assert.Empty(server.Requests);
            ChatMessage[] messages = [new(ChatRole.System, "System fixture."), .. TestServer.Messages];
            Assert.Equal("Hello", (await direct.GetResponseAsync(messages, new() { Instructions = "Instructions fixture." })).Text);
            Assert.Equal("Hello", (await persisted.GetResponseAsync(TestServer.Messages)).Text);

            TestServer.ObservedRequest[] requests = server.Requests.ToArray();
            Assert.All(requests, request => AssertNativeRequest(request, HttpMethod.Post, "/v1/messages"));
            Assert.Equal(new[] { "fixture-claude-key", "persisted-key" }, requests.Select(request => request.ApiKey));
            Assert.Equal(Sonnet, requests[0].Json().GetProperty("model").GetString());
            Assert.Equal("Instructions fixture.\n\nSystem fixture.", requests[0].Json().GetProperty("system").GetString());
            Assert.Equal(Haiku, requests[1].Json().GetProperty("model").GetString());
            Assert.Equal(512, requests[1].Json().GetProperty("max_tokens").GetInt32());
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Missing_key_and_custom_endpoint_fail_before_network()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new() { CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(null) });
        using IChatClient client = await context.CreateChatClientAsync(Target);
        Assert.Equal(OdAiErrorKind.CredentialUnavailable,
            (await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync(
                Target with { Endpoint = new Uri("https://example.test/") }))).Kind);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Streams_text_and_requires_message_stop(bool complete)
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(Sse(complete ? StreamEvents : StreamEvents[..^1])) };
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        await using var stream = client.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator();
        Assert.True(await stream.MoveNextAsync());
        Assert.Equal("Hello", stream.Current.Text);
        Assert.Equal("msg_stream", stream.Current.ResponseId);
        if (complete)
        {
            Assert.True(await stream.MoveNextAsync());
            Assert.Equal(ChatFinishReason.Stop, stream.Current.FinishReason);
            UsageDetails usage = Assert.Single(stream.Current.Contents.OfType<UsageContent>()).Details;
            Assert.Equal(5, usage.InputTokenCount);
            Assert.Equal(4, usage.OutputTokenCount);
            Assert.Equal(9, usage.TotalTokenCount);
            Assert.False(await stream.MoveNextAsync());
        }
        else
        {
            var error = await Assert.ThrowsAsync<OdAiException>(() => stream.MoveNextAsync().AsTask());
            Assert.Equal(OdAiErrorKind.IncompleteResponse, error.Kind);
        }
        Assert.True(Assert.Single(server.Requests).Json().GetProperty("stream").GetBoolean());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Response_reads_observe_cancellation_and_deadline(bool callerCancellation)
    {
        using var paused = new PausedStream("", "");
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(paused)) };
        var target = callerCancellation ? Target : Target with { RequestTimeout = TimeSpan.FromSeconds(2) };
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(target);
        using var cancellation = new CancellationTokenSource();
        Task<ChatResponse> response = client.GetResponseAsync(TestServer.Messages, cancellationToken: cancellation.Token);
        await paused.Reading.Task.WaitAsync(TimeSpan.FromSeconds(5));
        if (callerCancellation)
        {
            await cancellation.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => response);
        }
        else
            Assert.Equal(OdAiErrorKind.Timeout, (await Assert.ThrowsAsync<OdAiException>(() => response)).Kind);
        Assert.True(paused.CancellationObserved.Task.IsCompletedSuccessfully);
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "rate_limit_error", OdAiErrorKind.RateLimited, false)]
    [InlineData(HttpStatusCode.TooManyRequests, null, OdAiErrorKind.RateLimited, true)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "overloaded_error", OdAiErrorKind.ProviderFailure, true)]
    [InlineData(HttpStatusCode.ServiceUnavailable, null, OdAiErrorKind.ProviderFailure, false)]
    [InlineData(HttpStatusCode.PaymentRequired, "billing_error", OdAiErrorKind.QuotaExceeded, false)]
    public async Task Http_errors_are_classified_and_sanitized_without_retry(
        HttpStatusCode status, string? providerError, OdAiErrorKind expected, bool streaming)
    {
        const string detail = "private fixture detail";
        string body = providerError is null
            ? $"<html>{detail}</html>"
            : JsonSerializer.Serialize(new { type = "error", error = new { type = providerError, message = detail } });
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(body, status)) };
        var diagnostics = new ConcurrentQueue<OdAiEvent>();
        OdAiException error;

        await using (var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) => Key(reference),
            EventSink = (item, _) =>
            {
                diagnostics.Enqueue(item);
                return ValueTask.CompletedTask;
            }
        }))
        {
            using IChatClient client = await context.CreateChatClientAsync(Target);
            error = await Assert.ThrowsAsync<OdAiException>(() => streaming
                ? client.GetStreamingResponseAsync(TestServer.Messages).ToChatResponseAsync()
                : client.GetResponseAsync(TestServer.Messages));
        }

        Assert.Equal(expected, error.Kind);
        Assert.Equal(status, error.StatusCode);
        Assert.DoesNotContain(detail, error.ToString());
        Assert.DoesNotContain(Target.CredentialReference!, error.ToString());
        AssertNativeRequest(Assert.Single(server.Requests), HttpMethod.Post, "/v1/messages");
        OdAiEvent failure = Assert.Single(diagnostics, item =>
            item.Operation == OdAiOperation.Inference && item.Stage == OdAiStage.Failed);
        Assert.Equal(expected, failure.Error);
        Assert.DoesNotContain(diagnostics, item =>
            item.Operation == OdAiOperation.Inference && item.Stage == OdAiStage.Completed);
        Assert.DoesNotContain(detail, string.Join(' ', diagnostics));
        Assert.DoesNotContain(Target.CredentialReference!, string.Join(' ', diagnostics));
        Assert.DoesNotContain(TestServer.Messages[0].Text!, string.Join(' ', diagnostics));
    }

    [Theory]
    [InlineData(3, """{"type":"message_stop"}""", OdAiErrorKind.InvalidResponse)]
    [InlineData(4, """{"type":"message_stop"}""", OdAiErrorKind.InvalidResponse)]
    [InlineData(5, """{"type":"message_delta","delta":{"stop_reason":"end_turn"}}""", OdAiErrorKind.InvalidResponse)]
    [InlineData(4, """{"type":"message_delta","delta":{"stop_reason":"pause_turn"}}""", OdAiErrorKind.IncompleteResponse)]
    public async Task Ambiguous_stream_termination_preserves_partial_text_and_never_retries(
        int prefixLength, string terminalFrame, OdAiErrorKind expected)
    {
        var server = new TestServer
        {
            Reply = (_, _) => Task.FromResult(Sse([.. StreamEvents[..prefixLength], terminalFrame]))
        };
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        await using var stream = client.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator();

        Assert.True(await stream.MoveNextAsync());
        Assert.Equal("Hello", stream.Current.Text);
        Assert.Null(stream.Current.FinishReason);
        var error = await Assert.ThrowsAsync<OdAiException>(() => stream.MoveNextAsync().AsTask());
        Assert.Equal(expected, error.Kind);
        AssertNativeRequest(Assert.Single(server.Requests), HttpMethod.Post, "/v1/messages");
    }

    [Fact]
    public async Task Refusal_and_in_band_errors_do_not_expose_provider_details()
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(
            """{"type":"message","role":"assistant","id":"msg_refusal","model":"claude-sonnet-5-5","content":[],"stop_reason":"refusal","stop_details":{"message":"private fixture detail"}}""")) };
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        var refusal = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages));
        Assert.Equal(OdAiErrorKind.ProviderFailure, refusal.Kind);
        Assert.Contains("refused", refusal.Message);
        Assert.DoesNotContain("private fixture detail", refusal.Message);

        server.Reply = (_, _) => Task.FromResult(Sse(
            [.. StreamEvents[..3], """{"type":"error","error":{"type":"rate_limit_error","message":"private fixture detail"}}"""]));
        await using var stream = client.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator();
        Assert.True(await stream.MoveNextAsync());
        var throttled = await Assert.ThrowsAsync<OdAiException>(() => stream.MoveNextAsync().AsTask());
        Assert.Equal(OdAiErrorKind.RateLimited, throttled.Kind);
        Assert.DoesNotContain("private fixture detail", throttled.Message);
    }

    [Theory]
    [InlineData(0, """{"type":"content_block_start","index":0,"content_block":{"type":"text","text":""}}""")]
    [InlineData(1, """{"type":"content_block_start","index":0,"content_block":{"type":"tool_use"}}""")]
    [InlineData(2, """{"type":"content_block_delta","index":0}""")]
    [InlineData(2, """{"type":"content_block_delta","index":0,"delta":{"type":"input_json_delta","partial_json":"{}"}}""")]
    [InlineData(3, """{"type":"content_block_stop","index":1}""")]
    [InlineData(4, """{"type":"message_delta","delta":null}""")]
    [InlineData(4, """{"type":"message_delta","delta":{"stop_reason":"tool_use"}}""")]
    public async Task Invalid_stream_transitions_are_rejected_without_retry(int prefixLength, string invalidFrame)
    {
        var server = new TestServer { Reply = (_, _) =>
            Task.FromResult(Sse([.. StreamEvents[..prefixLength], invalidFrame])) };
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);

        var error = await Assert.ThrowsAsync<OdAiException>(() =>
            client.GetStreamingResponseAsync(TestServer.Messages).ToChatResponseAsync());
        Assert.Equal(OdAiErrorKind.InvalidResponse, error.Kind);
        AssertNativeRequest(Assert.Single(server.Requests), HttpMethod.Post, "/v1/messages");
    }

    [Theory]
    [InlineData("max_tokens", """{"ok":true}""")]
    [InlineData("end_turn", "")]
    public async Task Structured_output_requires_nonempty_text_and_completed_turn(string stop, string text)
    {
        var server = new TestServer { Reply = (_, _) =>
            Task.FromResult(TestServer.Json(Message(Sonnet, new { type = "text", text }, stop))) };
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        var options = new ChatOptions { ResponseFormat = ChatResponseFormat.ForJsonSchema(Parse(Schema), "result") };

        var error = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages, options));
        Assert.Equal(OdAiErrorKind.InvalidResponse, error.Kind);
        Assert.Contains("did not complete a structured response", error.Message);
        AssertNativeRequest(Assert.Single(server.Requests), HttpMethod.Post, "/v1/messages");
    }

    [Fact]
    public async Task Thinking_stream_blocks_do_not_interrupt_visible_text_or_leak_into_updates()
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(Sse(
        [
            StreamEvents[0],
            """{"type":"content_block_start","index":0,"content_block":{"type":"thinking","thinking":""}}""",
            """{"type":"content_block_delta","index":0,"delta":{"type":"thinking_delta","thinking":"fixture reasoning"}}""",
            """{"type":"content_block_delta","index":0,"delta":{"type":"signature_delta","signature":"fixture signature"}}""",
            StreamEvents[3],
            """{"type":"content_block_start","index":1,"content_block":{"type":"text","text":"Hello"}}""",
            """{"type":"content_block_stop","index":1}""",
            .. StreamEvents[4..]
        ])) };
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);

        ChatResponse result = await client.GetStreamingResponseAsync(TestServer.Messages).ToChatResponseAsync();
        Assert.Equal("Hello", result.Text);
        Assert.Equal(ChatFinishReason.Stop, result.FinishReason);
        Assert.DoesNotContain(result.Messages.SelectMany(message => message.Contents), content => content is TextReasoningContent);
    }

    [Theory]
    [InlineData(Sonnet, "png", "image/png")]
    [InlineData(Haiku, "jpeg", "image/jpeg")]
    public async Task Qualified_models_accept_image_pdf_and_validate_structured_output(string model, string extension, string mediaType)
    {
        using Stream fixture = typeof(ClaudeTests).Assembly.GetManifestResourceStream($"OD.AI.Tests.ImageFixtures.image.{extension}")!;
        using var buffer = new MemoryStream();
        fixture.CopyTo(buffer);
        byte[] image = buffer.ToArray();
        byte[] pdf = ExtendedChatTests.CreatePdf();
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(
            Message(model, new { type = "text", text = """{"ok":true}""" }))) };
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target with { Model = model });
        ChatMessage[] messages = [new(ChatRole.User,
            [new TextContent("Check the attachments."), new DataContent(image, mediaType), new DataContent(pdf, "application/pdf")])];
        var options = new ChatOptions { ResponseFormat = ChatResponseFormat.ForJsonSchema(Parse(Schema), "result") };
        Assert.Equal("""{"ok":true}""", (await client.GetResponseAsync(messages, options)).Text);

        JsonElement body = Assert.Single(server.Requests).Json();
        JsonElement format = body.GetProperty("output_config").GetProperty("format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        Assert.True(JsonElement.DeepEquals(Parse(Schema), format.GetProperty("schema")));
        JsonElement parts = body.GetProperty("messages")[0].GetProperty("content");
        Assert.Equal("image", parts[1].GetProperty("type").GetString());
        Assert.Equal(mediaType, parts[1].GetProperty("source").GetProperty("media_type").GetString());
        Assert.Equal(Convert.ToBase64String(image), parts[1].GetProperty("source").GetProperty("data").GetString());
        Assert.Equal("document", parts[2].GetProperty("type").GetString());
        Assert.Equal(Convert.ToBase64String(pdf), parts[2].GetProperty("source").GetProperty("data").GetString());

        server.Reply = (_, _) => Task.FromResult(TestServer.Json(Message(model, new { type = "text", text = """{"ok":"yes"}""" })));
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(messages, options))).Kind);
    }

    [Theory]
    [InlineData(Sonnet)]
    [InlineData(Haiku)]
    public async Task Tools_use_native_blocks_and_the_host_controls_execution(string model)
    {
        int invocations = 0;
        var function = AIFunctionFactory.Create((string city) => { invocations++; return "clear"; }, "lookup_weather");
        var options = new ChatOptions { Tools = [function], ToolMode = ChatToolMode.Auto, AllowMultipleToolCalls = false };
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(TestServer.Json(request.Json().GetProperty("messages").GetArrayLength() == 1
                ? MessageWithBlocks(model,
                    [new { type = "thinking", thinking = "", signature = "fixture-signature" },
                     new { type = "tool_use", id = "toolu_fixture", name = "lookup_weather", input = new { city = "Lyon" } }],
                    "tool_use")
                : Message(model, new { type = "text", text = "Clear." })))
        };
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target with { Model = model });
        ChatResponse result = await client.GetResponseAsync(TestServer.Messages, options);
        var call = Assert.Single(Assert.Single(result.Messages).Contents.OfType<FunctionCallContent>());
        Assert.Equal(ChatFinishReason.ToolCalls, result.FinishReason);
        Assert.Equal("lookup_weather", call.Name);
        Assert.Equal("Lyon", Assert.IsType<JsonElement>(call.Arguments!["city"]).GetString());
        Assert.Equal(0, invocations);

        ChatMessage[] next = [.. TestServer.Messages, .. result.Messages,
            new(ChatRole.Tool, [new FunctionResultContent(call.CallId, "clear")])];
        Assert.Equal("Clear.", (await client.GetResponseAsync(next, options)).Text);
        Assert.Equal(0, invocations);
        TestServer.ObservedRequest[] requests = server.Requests.ToArray();
        Assert.Equal(2, requests.Length);
        JsonElement first = requests[0].Json();
        Assert.Equal("lookup_weather", first.GetProperty("tools")[0].GetProperty("name").GetString());
        Assert.True(first.GetProperty("tool_choice").GetProperty("disable_parallel_tool_use").GetBoolean());
        JsonElement messages = requests[1].Json().GetProperty("messages");
        Assert.Equal("assistant", messages[1].GetProperty("role").GetString());
        JsonElement assistant = messages[1].GetProperty("content");
        Assert.Equal("fixture-signature", assistant[0].GetProperty("signature").GetString());
        Assert.Equal("toolu_fixture", assistant[1].GetProperty("id").GetString());
        Assert.Equal("user", messages[2].GetProperty("role").GetString());
        Assert.Equal("toolu_fixture", messages[2].GetProperty("content")[0].GetProperty("tool_use_id").GetString());
    }

    [Fact]
    public async Task Reports_capabilities_and_rejects_incompatible_formats_models_and_options()
    {
        var server = new TestServer();
        await using var context = await OpenAsync(server);
        var other = Target with { Model = "unqualified-claude-model" };
        ChatCapabilities supported = await context.GetChatCapabilitiesAsync(Target);
        ChatCapabilities unqualified = await context.GetChatCapabilitiesAsync(other);
        Assert.Equal(CapabilityStatus.Supported, supported.StructuredOutput.Status);
        Assert.Equal(CapabilityStatus.Supported, supported.ToolCalling.Status);
        Assert.Equal(CapabilityStatus.Supported, supported.ImageInput.Status);
        Assert.Equal(CapabilityStatus.Supported, supported.DocumentInput.Status);
        Assert.Equal(CapabilityStatus.Unsupported, supported.Temperature.Status);
        Assert.Equal(CapabilityStatus.Unsupported, unqualified.DocumentInput.Status);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        using IChatClient plain = await context.CreateChatClientAsync(other);
        ChatMessage[] bad = [new(ChatRole.User, [new DataContent("unsupported"u8.ToArray(), "text/csv")])];
        ChatMessage[] pdf = [new(ChatRole.User, [new DataContent(ExtendedChatTests.CreatePdf(), "application/pdf")])];
        Func<Task>[] attempts =
        [
            () => client.GetResponseAsync(bad),
            () => plain.GetResponseAsync(pdf),
            () => client.GetResponseAsync(TestServer.Messages, new() { Temperature = 1 }),
            () => client.GetResponseAsync(TestServer.Messages, new() { ModelId = Haiku }),
            () => client.GetResponseAsync(TestServer.Messages, new() { ToolMode = ChatToolMode.RequireAny })
        ];
        foreach (Func<Task> attempt in attempts)
            Assert.Equal(OdAiErrorKind.InvalidConfiguration, (await Assert.ThrowsAsync<OdAiException>(attempt)).Kind);
        Assert.Empty(server.Requests);
    }

    private static Task<OdAiContext> OpenAsync(TestServer server) =>
        server.OpenAsync(new() { CredentialResolver = (reference, _) => Key(reference) });

    private static ValueTask<OdAiCredential?> Key(string reference) =>
        ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, reference));

    private static void AssertNativeRequest(TestServer.ObservedRequest request, HttpMethod method, string path)
    {
        Assert.Equal(method, request.Method);
        Assert.Equal("https://api.anthropic.com", request.Uri.GetLeftPart(UriPartial.Authority));
        Assert.Equal(path, request.Uri.AbsolutePath);
        Assert.Equal("2026-10-21", request.AnthropicVersion);
        Assert.Null(request.Authorization);
    }

    private static string Message(string model, object block, string stop = "end_turn") =>
        MessageWithBlocks(model, [block], stop);

    private static string MessageWithBlocks(string model, object[] blocks, string stop) =>
        JsonSerializer.Serialize(new
        {
            type = "message", role = "assistant", id = "msg_fixture", model,
            content = blocks, stop_reason = stop, usage = new { input_tokens = 3, output_tokens = 4 }
        });

    private static JsonElement Parse(string text)
    {
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    private static HttpResponseMessage Sse(string[] events)
    {
        var answer = TestServer.Json(string.Concat(events.Select(body => $"data: {body}\n\n")));
        answer.Content.Headers.ContentType = new MediaTypeHeaderValue("text/event-stream");
        return answer;
    }
}
