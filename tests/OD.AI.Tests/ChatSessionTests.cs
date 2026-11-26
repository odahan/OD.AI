using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Qualifies session statistics through the public chat client and simulated provider responses.</summary>
public sealed class ChatSessionTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private const string Finished = """{"model":"test","done":true,"done_reason":"stop","message":{"role":"assistant","content":"lo"},"prompt_eval_count":4,"eval_count":2}""";

    [Fact]
    public async Task Overlapping_calls_share_one_snapshot_but_other_clients_are_isolated()
    {
        var bothStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int started = 0;
        var server = new TestServer
        {
            Reply = async (_, token) =>
            {
                if (Interlocked.Increment(ref started) == 2)
                    bothStarted.TrySetResult();
                await release.Task.WaitAsync(token);
                return TestServer.Json(Finished);
            }
        };
        await using var context = await server.OpenAsync();
        await context.SetMemoryProfileAsync("shared", new ChatTarget(ChatProvider.Ollama, "test"));
        using IChatClient client = await context.CreateChatClientAsync("shared");
        using IChatClient other = await context.CreateChatClientAsync("shared");
        ChatSessionStatistics statistics = Assert.IsType<ChatSessionStatistics>(client.GetService<ChatSessionStatistics>());
        Assert.Same(statistics, client.GetService<ChatSessionStatistics>());
        Assert.Null(client.GetService<ChatSessionStatistics>("unknown"));

        Task<ChatResponse> first = client.GetResponseAsync(TestServer.Messages);
        Task<ChatResponse> second = client.GetResponseAsync(TestServer.Messages);
        await bothStarted.Task.WaitAsync(Deadline);
        ChatSessionSnapshot before = statistics.GetSnapshot();
        Assert.Equal(0, before.EndedCalls);
        Assert.Null(before.InputTokens.ObservedTokens);
        release.SetResult();
        await Task.WhenAll(first, second).WaitAsync(Deadline);

        ChatSessionSnapshot snapshot = statistics.GetSnapshot();
        Assert.Equal(0, before.EndedCalls);
        Assert.Equal(2, snapshot.CompletedCalls);
        Assert.Equal(2, snapshot.EndedCalls);
        Assert.Equal(new ChatTokenStatistics(8m, 2), snapshot.InputTokens);
        Assert.Equal(new ChatTokenStatistics(4m, 2), snapshot.OutputTokens);
        Assert.Equal(new ChatTokenStatistics(12m, 2), snapshot.TotalTokens);
        Assert.True(snapshot.CumulativeCallDuration > TimeSpan.Zero);
        Assert.Equal(0, snapshot.StreamsWithVisibleText);
        Assert.Equal(0, other.GetService<ChatSessionStatistics>()!.GetSnapshot().EndedCalls);
    }

    [Fact]
    public async Task Failure_cancellation_and_abandonment_have_distinct_outcomes()
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(TestServer.Fragment)) };
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "test"));
        await using (var early = client.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator())
            Assert.True(await early.MoveNextAsync());

        using var cancellation = new CancellationTokenSource();
        await using (var reader = client.GetStreamingResponseAsync(TestServer.Messages, cancellationToken: cancellation.Token).GetAsyncEnumerator())
        {
            Assert.True(await reader.MoveNextAsync());
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reader.MoveNextAsync().AsTask());
        }

        var failure = await Assert.ThrowsAsync<OdAiException>(() =>
            client.GetStreamingResponseAsync(TestServer.Messages).ToChatResponseAsync());
        Assert.Equal(OdAiErrorKind.IncompleteResponse, failure.Kind);

        ChatSessionSnapshot snapshot = client.GetService<ChatSessionStatistics>()!.GetSnapshot();
        Assert.Equal(3, snapshot.EndedCalls);
        Assert.Equal(0, snapshot.CompletedCalls);
        Assert.Equal(1, snapshot.FailedCalls);
        Assert.Equal(1, snapshot.CancelledCalls);
        Assert.Equal(1, snapshot.InterruptedCalls);
        Assert.Equal(3, snapshot.StreamsWithVisibleText);
        Assert.True(snapshot.CumulativeTimeToFirstVisibleText > TimeSpan.Zero);
        Assert.True(snapshot.CumulativeTimeToFirstVisibleText <= snapshot.CumulativeCallDuration);
        Assert.Equal(default, snapshot.InputTokens);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Streaming_usage_is_counted_once_per_metric_and_only_official_requests_include_usage(bool official)
    {
        const string text = """{"choices":[{"delta":{"content":"Hello"},"finish_reason":"stop"}]}""";
        const string input = """{"choices":[],"usage":{"prompt_tokens":4}}""";
        const string output = """{"choices":[],"usage":{"completion_tokens":0,"total_tokens":4}}""";
        var server = new TestServer
        {
            Reply = (_, _) => Task.FromResult(TestServer.Json(
                string.Concat(new[] { text, input, input, output, "[DONE]" }.Select(frame => $"data: {frame}\n\n"))))
        };
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, "synthetic-key"))
        });
        using IChatClient client = await context.CreateChatClientAsync(official ? OpenAiProviderTests.Official : OpenAiProviderTests.Compatible);
        await foreach (ChatResponseUpdate update in client.GetStreamingResponseAsync(TestServer.Messages))
        {
            _ = update;
        }

        ChatSessionSnapshot snapshot = client.GetService<ChatSessionStatistics>()!.GetSnapshot();
        Assert.Equal(1, snapshot.CompletedCalls);
        Assert.Equal(1, snapshot.StreamsWithVisibleText);
        Assert.Equal(new ChatTokenStatistics(4m, 1), snapshot.InputTokens);
        Assert.Equal(new ChatTokenStatistics(0m, 1), snapshot.OutputTokens);
        Assert.Equal(new ChatTokenStatistics(4m, 1), snapshot.TotalTokens);
        var request = Assert.Single(server.Requests).Json();
        Assert.Equal(official, request.TryGetProperty("stream_options", out var options));
        if (official)
            Assert.True(options.GetProperty("include_usage").GetBoolean());
    }

    [Fact]
    public async Task Missing_and_partial_usage_have_independent_coverage()
    {
        int request = 0;
        var server = new TestServer
        {
            Reply = (_, _) => Task.FromResult(TestServer.Json(Interlocked.Increment(ref request) == 1 ? TestServer.Full :
                """{"model":"test","done":true,"message":{"role":"assistant","content":"Hello"},"prompt_eval_count":0}"""))
        };
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "test"));
        await client.GetResponseAsync(TestServer.Messages);
        await client.GetResponseAsync(TestServer.Messages);

        ChatSessionSnapshot snapshot = client.GetService<ChatSessionStatistics>()!.GetSnapshot();
        Assert.Equal(2, snapshot.CompletedCalls);
        Assert.Equal(new ChatTokenStatistics(0m, 1), snapshot.InputTokens);
        Assert.Equal(default, snapshot.OutputTokens);
        Assert.Equal(default, snapshot.TotalTokens);
    }
}
