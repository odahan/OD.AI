using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Verifies terminal SSE, cancellation boundaries, classified errors, and content-free diagnostics.</summary>
public sealed class OpenAiStreamingTests
{
    private const string First = """{"id":"stream-id","choices":[{"index":0,"delta":{"content":"Hel"},"finish_reason":null}]}""";
    private const string Last = """{"id":"stream-id","choices":[{"index":0,"delta":{"content":"lo"},"finish_reason":"stop"}]}""";
    private const string Usage = """{"id":"stream-id","choices":[],"usage":{"prompt_tokens":2,"completion_tokens":3,"total_tokens":5}}""";
    private static readonly TimeSpan TestDeadline = TimeSpan.FromSeconds(12);

    [Fact]
    public async Task Sse_requires_both_finish_reason_and_done_and_preserves_usage()
    {
        var server = OpenAiProviderTests.Server();
        server.Reply = (_, _) => Task.FromResult(TestServer.Json(Sse(First, Last, Usage, "[DONE]")));
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(OpenAiProviderTests.Compatible);
        ChatResponse result = await client.GetStreamingResponseAsync(TestServer.Messages).ToChatResponseAsync();

        Assert.Equal("Hello", result.Text);
        Assert.Equal(ChatFinishReason.Stop, result.FinishReason);
        Assert.Equal(5, result.Usage?.TotalTokenCount);
        Assert.True(Assert.Single(server.Requests).Json().GetProperty("stream").GetBoolean());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Missing_either_terminal_signal_retains_partial_text_and_never_retries(bool includeDone)
    {
        var server = OpenAiProviderTests.Server();
        server.Reply = (_, _) => Task.FromResult(TestServer.Json(includeDone ? Sse(First, "[DONE]") : Sse(First, Last)));
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(OpenAiProviderTests.Compatible);
        await using var reader = client.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator();
        Assert.True(await reader.MoveNextAsync());
        Assert.Equal("Hel", reader.Current.Text);
        var error = await Assert.ThrowsAsync<OdAiException>(async () =>
        {
            while (await reader.MoveNextAsync()) { }
        });
        Assert.Equal(OdAiErrorKind.IncompleteResponse, error.Kind);
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task In_band_quota_failure_after_text_is_classified_and_keeps_diagnostics_expurgated()
    {
        const string inBandError = """{"error":{"code":"insufficient_quota","message":"raw-secret-body"}}""";
        var server = OpenAiProviderTests.Server();
        server.Reply = (_, _) => Task.FromResult(TestServer.Json(Sse(First, inBandError, "[DONE]")));
        var events = new ConcurrentQueue<OdAiEvent>();
        await using (var context = await server.OpenAsync(new()
        {
            CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, "fake-secret-key")),
            EventSink = (item, _) => { events.Enqueue(item); return ValueTask.CompletedTask; }
        }))
        {
            IChatClient client = await context.CreateChatClientAsync(OpenAiProviderTests.Official);
            try
            {
                await using var reader = client.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator();
                Assert.True(await reader.MoveNextAsync());
                Assert.Equal("Hel", reader.Current.Text);
                var error = await Assert.ThrowsAsync<OdAiException>(() => reader.MoveNextAsync().AsTask());
                Assert.Equal(OdAiErrorKind.QuotaExceeded, error.Kind);
                Assert.DoesNotContain("raw-secret-body", error.ToString());
            }
            finally
            {
                await ((IAsyncDisposable)client).DisposeAsync();
            }
        }

        var inference = events.Where(value => value.Operation == OdAiOperation.Inference).ToArray();
        Assert.Equal(new[] { OdAiStage.Started, OdAiStage.FirstVisibleText, OdAiStage.Failed }, inference.Select(value => value.Stage));
        Assert.Equal(OdAiErrorKind.QuotaExceeded, inference[^1].Error);
        Assert.Single(inference.Select(value => value.OperationId).Distinct());
        Assert.All(events, item =>
        {
            Assert.DoesNotContain("fake-secret-key", item.ToString());
            Assert.DoesNotContain("synthetic secret test prompt", item.ToString());
            Assert.DoesNotContain("raw-secret-body", item.ToString());
        });
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, """{"error":{"message":"raw-sensitive-body"}}""", OdAiErrorKind.AccessDenied)]
    [InlineData(HttpStatusCode.NotFound, """{"error":{"code":"model_not_found","message":"raw-sensitive-body"}}""", OdAiErrorKind.ModelNotFound)]
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":{"code":"insufficient_quota","message":"raw-sensitive-body"}}""", OdAiErrorKind.QuotaExceeded)]
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":{"code":"rate_limit_exceeded","message":"raw-sensitive-body"}}""", OdAiErrorKind.RateLimited)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "raw-sensitive-body", OdAiErrorKind.ProviderFailure)]
    [InlineData(HttpStatusCode.OK, "raw-sensitive-body", OdAiErrorKind.InvalidResponse)]
    public async Task Http_errors_are_sanitized_and_each_request_is_sent_once(HttpStatusCode status, string body, OdAiErrorKind kind)
    {
        var server = OpenAiProviderTests.Server();
        server.Reply = (_, _) => Task.FromResult(TestServer.Json(body, status));
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(OpenAiProviderTests.Compatible);

        var error = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages));
        Assert.Equal(kind, error.Kind);
        Assert.DoesNotContain("raw-sensitive-body", error.ToString());
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Deadline_and_caller_cancellation_interrupt_body_reads(bool callerCancels)
    {
        var blocked = new PausedStream("", "");
        var server = OpenAiProviderTests.Server();
        server.Reply = (_, _) => Task.FromResult(TestServer.Stream(blocked));
        await using var context = await server.OpenAsync();
        IChatClient client = await context.CreateChatClientAsync(OpenAiProviderTests.Compatible with
        {
            RequestTimeout = TimeSpan.FromSeconds(callerCancels ? 10 : 2)
        });
        using var cancellation = new CancellationTokenSource();
        try
        {
            await using var reader = client.GetStreamingResponseAsync(TestServer.Messages, cancellationToken: cancellation.Token)
                .GetAsyncEnumerator();
            Task<bool> pending = reader.MoveNextAsync().AsTask();
            Task first = await Task.WhenAny(blocked.Reading.Task, pending).WaitAsync(TestDeadline);
            if (first == pending)
            {
                await pending;
                Assert.Fail("The response ended before reading its body.");
            }
            if (callerCancels)
            {
                cancellation.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(TestDeadline));
            }
            else
            {
                var error = await Assert.ThrowsAsync<OdAiException>(() => pending.WaitAsync(TestDeadline));
                Assert.Equal(OdAiErrorKind.Timeout, error.Kind);
            }

            await blocked.CancellationObserved.Task.WaitAsync(TestDeadline);
        }
        finally
        {
            await ((IAsyncDisposable)client).DisposeAsync();
        }

        Assert.Single(server.Requests);
        Assert.Single(server.Disposals);
    }

    private static string Sse(params string[] values) => string.Concat(values.Select(value => $"data: {value}\n\n"));
}

