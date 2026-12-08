using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Verifies streaming, asynchronous dispatch, and client ownership through MAF.</summary>
public sealed class InferenceTests
{
    private static readonly ChatTarget Target = new(ChatProvider.Ollama, "test");
    private static readonly TimeSpan TestDeadline = TimeSpan.FromSeconds(8);

    [Fact]
    public async Task Ollama_metrics_follow_the_response_without_changing_text_or_usage()
    {
        const string final = """
            {"model":"test","done":true,"done_reason":"stop","message":{"role":"assistant","content":"Hello"},
             "total_duration":100000000,"load_duration":0,"prompt_eval_duration":-1,"eval_duration":25000000,
             "prompt_eval_count":12,"eval_count":3}
            """;
        var server = new TestServer { Reply = (request, _) => Task.FromResult(
            request.Json().GetProperty("stream").GetBoolean() ? TestServer.Stream(final.ReplaceLineEndings("").Replace("""eval_count":3""", """eval_count":5""")) : TestServer.Json(final)) };
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(Target);

        var complete = client.GetResponseAsync(TestServer.Messages);
        var streamed = client.GetStreamingResponseAsync(TestServer.Messages).ToChatResponseAsync();
        await Task.WhenAll(complete, streamed);
        var expected = new OllamaGenerationMetrics(TimeSpan.FromMilliseconds(100), TimeSpan.Zero, null,
            TimeSpan.FromMilliseconds(25), 12, 3);
        Assert.Equal("Hello", (await complete).Text);
        Assert.Equal(15, (await complete).Usage!.TotalTokenCount);
        Assert.Equal(expected, OllamaGenerationMetrics.From(await complete));

        var streamingMetrics = expected with { OutputTokens = 5 };
        Assert.Equal("Hello", (await streamed).Text);
        Assert.Equal(17, (await streamed).Usage!.TotalTokenCount);
        Assert.Equal(streamingMetrics, OllamaGenerationMetrics.From(await streamed));
        await foreach (ChatResponseUpdate update in client.GetStreamingResponseAsync(TestServer.Messages))
        {
            Assert.Equal(streamingMetrics, OllamaGenerationMetrics.From(update));
            Assert.NotNull(update.RawRepresentation);
        }

        server.Reply = (_, _) => Task.FromResult(TestServer.Json(TestServer.Full));
        Assert.Null(OllamaGenerationMetrics.From(await client.GetResponseAsync(TestServer.Messages)));
    }

    [Theory]
    [InlineData(2147483648L, 2147483651L)]
    [InlineData(long.MaxValue, null)]
    public async Task Ollama_preserves_long_usage_counts_without_overflowing_the_total(long input, long? total)
    {
        string payload = System.Text.Json.JsonSerializer.Serialize(new
        {
            done = true,
            message = new { role = "assistant", content = "Hello" },
            prompt_eval_count = input,
            eval_count = 3
        });
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(payload)) };
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(Target);

        ChatResponse response = await client.GetResponseAsync(TestServer.Messages);
        Assert.Equal(input, response.Usage!.InputTokenCount);
        Assert.Equal(3, response.Usage.OutputTokenCount);
        Assert.Equal(total, response.Usage.TotalTokenCount);
        Assert.Equal(input, OllamaGenerationMetrics.From(response)!.InputTokens);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Ollama_rejects_unsupported_tool_options_before_sending(bool allowMultipleToolCalls)
    {
        var options = allowMultipleToolCalls
            ? new ChatOptions { AllowMultipleToolCalls = true }
            : new ChatOptions { ToolMode = ChatToolMode.Auto };
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(Target);

        var error = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages, options));
        Assert.Equal(OdAiErrorKind.InvalidConfiguration, error.Kind);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Real_loopback_stream_preserves_fragmented_utf8()
    {
        using var deadline = new CancellationTokenSource(TestDeadline);
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var endpoint = new Uri($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/");
        using IChatClient client = await OdAi.CreateChatClientAsync(Target with { Endpoint = endpoint }, deadline.Token);

        Task wire = RespondAsync();
        Task<ChatResponse> chat = client.GetStreamingResponseAsync(TestServer.Messages, cancellationToken: deadline.Token)
            .ToChatResponseAsync(cancellationToken: deadline.Token);
        await Task.WhenAll(wire, chat);

        ChatResponse result = await chat;
        Assert.Equal("Hello 🙂", result.Text);
        Assert.Equal(ChatFinishReason.Stop, result.FinishReason);
        Assert.False(listener.Pending());

        async Task RespondAsync()
        {
            using TcpClient accepted = await listener.AcceptTcpClientAsync(deadline.Token);
            accepted.NoDelay = true;
            using NetworkStream stream = accepted.GetStream();
            using var request = new StreamReader(stream, leaveOpen: true);
            Assert.Equal("POST /api/chat HTTP/1.1", await request.ReadLineAsync(deadline.Token));
            while (await request.ReadLineAsync(deadline.Token) is { Length: > 0 }) { }

            const string final = """{"model":"test","done":true,"done_reason":"stop","message":{"role":"assistant","content":"lo 🙂"}}""";
            byte[] body = Encoding.UTF8.GetBytes(TestServer.Fragment + "\n" + final + "\n");
            int split = Array.IndexOf(body, (byte)0xF0) + 1;
            Assert.True(split > 0);
            byte[] headers = Encoding.ASCII.GetBytes(
                $"HTTP/1.1 200 OK\r\nContent-Type: application/x-ndjson\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(headers, deadline.Token);
            await stream.WriteAsync(body.AsMemory(0, split), deadline.Token);
            await stream.WriteAsync(body.AsMemory(split), deadline.Token);
        }
    }

    [Fact]
    public async Task Normal_stream_completes_and_missing_terminal_chunk_fails_without_retry()
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(TestServer.Fragment, TestServer.Final)) };
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(Target);
        var updates = client.GetStreamingResponseAsync(TestServer.Messages);
        ChatResponse result = await updates.ToChatResponseAsync();
        Assert.Equal("Hello", result.Text);
        Assert.Equal(ChatFinishReason.Stop, result.FinishReason);
        Assert.Single(server.Requests);

        server.Reply = (_, _) => Task.FromResult(TestServer.Stream(TestServer.Fragment));
        await using var incomplete = client.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator();
        Assert.True(await incomplete.MoveNextAsync());
        Assert.Equal("Hel", incomplete.Current.Text);
        var error = await Assert.ThrowsAsync<OdAiException>(() => incomplete.MoveNextAsync().AsTask());
        Assert.Equal(OdAiErrorKind.IncompleteResponse, error.Kind);
        Assert.Equal(2, server.Requests.Count);
    }

    [Fact]
    public async Task Consumer_can_end_a_stream_and_clean_up_exactly_once()
    {
        var blocked = new PausedStream(TestServer.Fragment + "\n", TestServer.Final + "\n");
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(blocked)) };
        await using var context = await server.OpenAsync();
        IChatClient client = await context.CreateChatClientAsync(Target);
        await using (var reader = client.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator())
        {
            Assert.True(await reader.MoveNextAsync());
            Assert.Equal("Hel", reader.Current.Text);
        }

        client.Dispose();
        await ((IAsyncDisposable)client).DisposeAsync();
        Assert.Single(server.Disposals);
        Assert.Single(server.Requests);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => client.GetResponseAsync(TestServer.Messages));
    }

    [Fact]
    public async Task Request_deadline_interrupts_the_next_body_read()
    {
        var blocked = new PausedStream("", "");
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(blocked)) };
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(Target with { RequestTimeout = TimeSpan.FromSeconds(1) });
        await using var reader = client.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator();
        Task<bool> move = reader.MoveNextAsync().AsTask();
        await blocked.Reading.Task.WaitAsync(TestDeadline);
        var timeout = await Assert.ThrowsAsync<OdAiException>(() => move.WaitAsync(TestDeadline));
        Assert.Equal(OdAiErrorKind.Timeout, timeout.Kind);
        await blocked.CancellationObserved.Task.WaitAsync(TestDeadline);
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Client_disposal_cancels_an_active_read_without_residence_requests()
    {
        var blocked = new PausedStream("", "");
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(blocked)) };
        await using var context = await server.OpenAsync();
        IChatClient client = await context.CreateChatClientAsync(Target);
        await using var reader = client.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator();
        Task<bool> read = reader.MoveNextAsync().AsTask();
        await blocked.Reading.Task.WaitAsync(TestDeadline);
        await ((IAsyncDisposable)client).DisposeAsync().AsTask().WaitAsync(TestDeadline);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read.WaitAsync(TestDeadline));
        Assert.Single(server.Requests);
        Assert.Single(server.Disposals);
    }

    [Fact]
    public async Task Maf_can_run_over_the_standard_client_and_keeps_caller_ownership()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        IChatClient client = await context.CreateChatClientAsync(Target);
        try
        {
            var agent = new ChatClientAgent(client, instructions: "Use the fixture response.");
            AgentResponse answer = await agent.RunAsync("Synthetic user text");
            Assert.Equal("Hello", answer.Text);
            Assert.Empty(server.Disposals);
            var sent = Assert.Single(server.Requests).Json();
            Assert.Contains(sent.GetProperty("messages").EnumerateArray(),
                message => message.GetProperty("role").GetString() == "system");
        }
        finally
        {
            await ((IAsyncDisposable)client).DisposeAsync();
        }
        Assert.Single(server.Disposals);
    }

    [Fact]
    public async Task Sta_remains_responsive_and_a_second_request_survives_first_cancellation()
    {
        using var ui = new UiThread();
        var slow = new PausedStream(TestServer.Fragment + "\n", TestServer.Final + "\n");
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(request.Uri.Host == "slow.example"
                ? TestServer.Stream(slow) : TestServer.Json(TestServer.Full))
        };
        var eventThreads = new ConcurrentQueue<int>();
        var acquire = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancel = new CancellationTokenSource();
        Task run = ui.RunAsync(async () =>
        {
            int callerThread = Environment.CurrentManagedThreadId;
            await using var context = await server.OpenAsync(new()
            {
                EventSink = (_, _) =>
                {
                    eventThreads.Enqueue(Environment.CurrentManagedThreadId);
                    return ValueTask.CompletedTask;
                }
            });
            await context.SetMemoryProfileAsync("current", Target with { Endpoint = new("https://slow.example/") });
            IChatClient client = await context.CreateChatClientAsync("current");
            await using var reader = client.GetStreamingResponseAsync(ReadMessages(callerThread), cancellationToken: cancel.Token)
                .GetAsyncEnumerator();
            try
            {
                Assert.True(await reader.MoveNextAsync());
                Assert.Equal("Hel", reader.Current.Text);
                var pending = reader.MoveNextAsync().AsTask();
                await slow.Reading.Task.WaitAsync(TestDeadline);
                Assert.False(pending.IsCompleted);
                acquire.TrySetResult();

                await context.SetMemoryProfileAsync("current", Target with { Endpoint = new("https://fast.example/") });
                IChatClient other = await context.CreateChatClientAsync("current");
                try
                {
                    Assert.Equal("Hello", (await other.GetResponseAsync(ReadMessages(callerThread))).Text);
                    Assert.Equal(callerThread, Environment.CurrentManagedThreadId);
                    cancel.Cancel();
                    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(TestDeadline));
                }
                finally
                {
                    await ((IAsyncDisposable)other).DisposeAsync();
                }
            }
            finally
            {
                await ((IAsyncDisposable)client).DisposeAsync();
            }
            Assert.All(server.Requests, request => Assert.NotEqual(callerThread, request.Thread));
            Assert.All(server.Disposals, thread => Assert.NotEqual(callerThread, thread));
        });

        await run.WaitAsync(TestDeadline);
        Assert.True(acquire.Task.IsCompletedSuccessfully);
        Assert.Equal(new[] { "slow.example", "fast.example" }, server.Requests.Select(request => request.Uri.Host));
        Assert.NotEmpty(eventThreads);
        Assert.DoesNotContain(ui.ThreadId, eventThreads);
    }

    private static IEnumerable<ChatMessage> ReadMessages(int callerThread)
    {
        Assert.NotEqual(callerThread, Environment.CurrentManagedThreadId);
        yield return TestServer.Messages[0];
    }

    /// <summary>Runs a synchronization context on an STA thread without depending on WPF.</summary>
    private sealed class UiThread : SynchronizationContext, IDisposable
    {
        private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _queue = new();
        private readonly Thread _thread;

        internal UiThread()
        {
            _thread = new Thread(Pump) { IsBackground = true };
            if (OperatingSystem.IsWindows())
                _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
        }

        internal int ThreadId => _thread.ManagedThreadId;

        public override void Post(SendOrPostCallback callback, object? state) => _queue.Add((callback, state));

        internal Task RunAsync(Func<Task> action)
        {
            var result = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Post(async _ =>
            {
                try
                {
                    await action();
                    result.TrySetResult();
                }
                catch (Exception error)
                {
                    result.TrySetException(error);
                }
            }, null);
            return result.Task;
        }

        public void Dispose()
        {
            _queue.CompleteAdding();
            if (_thread.Join(TestDeadline))
                _queue.Dispose();
        }

        private void Pump()
        {
            SetSynchronizationContext(this);
            foreach (var callback in _queue.GetConsumingEnumerable())
                callback.Callback(callback.State);
        }
    }
}

