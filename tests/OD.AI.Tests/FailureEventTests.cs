using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Checks terminal diagnostic stages separately for cancellation, timeout, provider error, and early exit.</summary>
public sealed class FailureEventTests
{
    [Fact]
    public async Task Invalid_context_options_report_invalid_configuration()
    {
        var server = new TestServer();
        foreach (OdAiOptions options in new OdAiOptions[]
        {
            new() { MaxResponseBytes = 0 },
            new() { EventCapacity = 0, EventSink = (_, _) => ValueTask.CompletedTask },
            new() { IsAppOpenSource = true, ChatGptAccount = new("Fixture app", null!) }
        })
        {
            var error = await Assert.ThrowsAsync<OdAiException>(() => server.OpenAsync(options));
            Assert.Equal(OdAiErrorKind.InvalidConfiguration, error.Kind);
        }
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Null_chat_messages_report_invalid_configuration_without_sending()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "fixture"));

        var error = await Assert.ThrowsAsync<OdAiException>(() =>
            client.GetResponseAsync((IEnumerable<ChatMessage>)null!));
        Assert.Equal(OdAiErrorKind.InvalidConfiguration, error.Kind);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData(OdAiOperation.CheckEmbeddingCapability)]
    [InlineData(OdAiOperation.Decide)]
    [InlineData(OdAiOperation.GenerateEmbeddings)]
    public async Task Precancelled_operations_skip_the_scheduled_work(OdAiOperation operation)
    {
        var trace = new ConcurrentQueue<OdAiEvent>();
        var server = new TestServer();
        var target = new EmbeddingTarget(ChatProvider.Ollama, "fixture");
        var token = new CancellationToken(canceled: true);
        await using (var context = await server.OpenAsync(new()
        {
            EventSink = (item, _) =>
            {
                trace.Enqueue(item);
                return ValueTask.CompletedTask;
            }
        }))
        {
            await using var decision = await context.CreateDecisionClientAsync(new ChatTarget(ChatProvider.Ollama, "fixture"));
            var embeddings = await context.CreateEmbeddingGeneratorAsync(target);
            await using var generatorOwner = (IAsyncDisposable)embeddings;
            Task pending = operation switch
            {
                OdAiOperation.CheckEmbeddingCapability => context.GetEmbeddingCapabilityAsync(target, token),
                OdAiOperation.Decide => decision.AskBinaryAsync("Fixture state.", "Is this a fixture?", token),
                OdAiOperation.GenerateEmbeddings => embeddings.GenerateAsync(["Fixture input."], cancellationToken: token),
                _ => throw new ArgumentOutOfRangeException(nameof(operation))
            };

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
            Assert.True(pending.IsCanceled);
        }

        Assert.DoesNotContain(trace, item => item.Operation == operation);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Each_interrupted_request_has_exactly_one_terminal_event()
    {
        var trace = new ConcurrentQueue<OdAiEvent>();
        var timeout = new PausedStream("", "");
        var cancelled = new PausedStream("", "");
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(request.Json().GetProperty("model").GetString() switch
            {
                "timeout" => TestServer.Stream(timeout),
                "cancelled" => TestServer.Stream(cancelled),
                "early-exit" => TestServer.Stream(TestServer.Fragment, TestServer.Final),
                _ => TestServer.Json("private response body", HttpStatusCode.BadRequest)
            })
        };

        await using (var context = await server.OpenAsync(new()
        {
            EventSink = (item, _) =>
            {
                trace.Enqueue(item);
                return ValueTask.CompletedTask;
            }
        }))
        {
            IChatClient timeoutClient = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "timeout")
            {
                RequestTimeout = TimeSpan.FromMilliseconds(200)
            });
            await using var response = timeoutClient.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator();
            var timeoutError = await Assert.ThrowsAsync<OdAiException>(() => response.MoveNextAsync().AsTask());
            Assert.Equal(OdAiErrorKind.Timeout, timeoutError.Kind);
            await ((IAsyncDisposable)timeoutClient).DisposeAsync();

            IChatClient cancelClient = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "cancelled"));
            using var source = new CancellationTokenSource();
            await using var cancelResponse = cancelClient.GetStreamingResponseAsync(TestServer.Messages,
                cancellationToken: source.Token).GetAsyncEnumerator();
            var pending = cancelResponse.MoveNextAsync().AsTask();
            await cancelled.Reading.Task.WaitAsync(TimeSpan.FromSeconds(5));
            source.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
            await ((IAsyncDisposable)cancelClient).DisposeAsync();

            IChatClient interrupted = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "early-exit"));
            await using (var partial = interrupted.GetStreamingResponseAsync(TestServer.Messages).GetAsyncEnumerator())
                Assert.True(await partial.MoveNextAsync());
            await ((IAsyncDisposable)interrupted).DisposeAsync();

            IChatClient failure = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "error"));
            var failureError = await Assert.ThrowsAsync<OdAiException>(() => failure.GetResponseAsync(TestServer.Messages));
            Assert.DoesNotContain("private response body", failureError.ToString());
            await ((IAsyncDisposable)failure).DisposeAsync();
        }

        var groups = trace.Where(item => item.Operation == OdAiOperation.Inference).GroupBy(item => item.OperationId).ToArray();
        Assert.Equal(4, groups.Length);
        Assert.All(groups, group =>
        {
            Assert.Equal(OdAiStage.Started, group.First().Stage);
            Assert.Single(group, item => item.Stage is not (OdAiStage.Started or OdAiStage.FirstVisibleText));
        });
        Assert.Equal(new[] { OdAiStage.TimedOut, OdAiStage.Cancelled, OdAiStage.Interrupted, OdAiStage.Failed },
            groups.Select(group => group.Last().Stage));
        Assert.DoesNotContain("private response body", string.Join(' ', trace));
        Assert.Equal(4, server.Requests.Count);
    }
}

