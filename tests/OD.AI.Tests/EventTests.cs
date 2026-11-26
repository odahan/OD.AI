using System.Collections.Concurrent;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Checks structured delivery, confidentiality and isolation from an unreliable sink.</summary>
public sealed class EventTests
{
    private static readonly ChatTarget Target = new(ChatProvider.Ollama, "test");
    private static readonly TimeSpan TestDeadline = TimeSpan.FromSeconds(8);

    [Fact]
    public async Task Metadata_does_not_emit_first_text_and_operations_correlate()
    {
        var staged = new PausedStream(TestServer.Metadata + "\n", TestServer.Fragment + "\n" + TestServer.Final + "\n");
        var events = new ConcurrentQueue<OdAiEvent>();
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(request.Uri.AbsolutePath switch
            {
                "/" => TestServer.Json("{}"),
                "/api/tags" => TestServer.Json("""{"models":[{"name":"test"}]}"""),
                _ => TestServer.Stream(staged)
            })
        };
        await using (var context = await server.OpenAsync(new()
        {
            EventSink = (value, _) => { events.Enqueue(value); return ValueTask.CompletedTask; }
        }))
        {
            await context.SetMemoryProfileAsync("fixture", Target);
            await context.TestConnectionAsync(Target);
            await context.DiscoverModelsAsync(Target);
            IChatClient client = await context.CreateChatClientAsync("fixture");
            try
            {
                Task<ChatResponse> pending = client.GetStreamingResponseAsync(TestServer.Messages).ToChatResponseAsync();
                await staged.Reading.Task.WaitAsync(TestDeadline);
                Assert.DoesNotContain(events, value => value.Stage == OdAiStage.FirstVisibleText);
                staged.Continue.TrySetResult();
                Assert.Equal("Hello", (await pending.WaitAsync(TestDeadline)).Text);
            }
            finally
            {
                staged.Continue.TrySetResult();
                await ((IAsyncDisposable)client).DisposeAsync();
            }
        }

        foreach (var group in events.GroupBy(value => value.OperationId))
        {
            Assert.Single(group.Select(value => value.Operation).Distinct());
            Assert.Equal(OdAiStage.Started, group.First().Stage);
            Assert.Equal(OdAiStage.Completed, group.Last().Stage);
            Assert.DoesNotContain("synthetic secret", string.Join(' ', group));
            Assert.DoesNotContain("Hello", string.Join(' ', group));
        }
        Assert.Equal(6, events.Select(value => value.Operation).Distinct().Count());
        var inference = events.Where(value => value.Operation == OdAiOperation.Inference).ToArray();
        Assert.Equal(new[] { OdAiStage.Started, OdAiStage.FirstVisibleText, OdAiStage.Completed },
            inference.Select(value => value.Stage));
        Assert.True(inference[1].Elapsed <= inference[2].Elapsed);
    }

    [Fact]
    public async Task Blocked_sink_drops_excess_events_and_shutdown_does_not_wait_for_host()
    {
        var server = new TestServer();
        var enter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var unblock = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var context = await server.OpenAsync(new()
        {
            EventCapacity = 1,
            EventSink = async (_, _) =>
            {
                enter.TrySetResult();
                await unblock.Task.ConfigureAwait(false);
            }
        });
        try
        {
            IChatClient client = await context.CreateChatClientAsync(Target);
            await enter.Task.WaitAsync(TestDeadline);
            Assert.Equal("Hello", (await client.GetResponseAsync(TestServer.Messages).WaitAsync(TestDeadline)).Text);
            await ((IAsyncDisposable)client).DisposeAsync();
            Assert.True(context.DroppedEventCount > 0);
            await context.DisposeAsync().AsTask().WaitAsync(TestDeadline);
            Assert.False(unblock.Task.IsCompleted);
        }
        finally
        {
            unblock.TrySetResult();
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_failing_sink_does_not_change_the_result()
    {
        var server = new TestServer();
        var context = await server.OpenAsync(new()
        {
            EventSink = (_, _) => throw new InvalidOperationException("Fixture sink failure.")
        });
        await using (context)
        {
            IChatClient client = await context.CreateChatClientAsync(Target);
            Assert.Equal("Hello", (await client.GetResponseAsync(TestServer.Messages)).Text);
            await ((IAsyncDisposable)client).DisposeAsync();
        }
        Assert.True(context.DroppedEventCount > 0);
    }
}

