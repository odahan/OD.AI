using System.Collections.Concurrent;
using System.Text;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Qualifies MAF runs against explicit OD.AI profile and ownership contracts.</summary>
public sealed class MafProfileTests
{
    private static readonly ChatTarget First = new(ChatProvider.Ollama, "primary") { Endpoint = new("https://primary.example/") };
    private static readonly ChatTarget Second = new(ChatProvider.Ollama, "secondary") { Endpoint = new("https://secondary.example/") };

    [Fact]
    public async Task Running_agent_keeps_its_stored_target_while_another_agent_uses_a_new_revision()
    {
        string path = Path.Combine(Path.GetTempPath(), $"odai-maf-{Guid.NewGuid():N}.json");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CancellationToken token = deadline.Token;
        var paused = new PausedStream(TestServer.Fragment + "\n", TestServer.Final + "\n");
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(request.Uri.Host == "primary.example" ? TestServer.Stream(paused) : TestServer.Json(TestServer.Full))
        };

        try
        {
            await using var context = await server.OpenAsync(new() { ProfileStore = new JsonChatProfileStore(path) });
            ChatProfile initial = await context.SaveProfileAsync("current", First, cancellationToken: token);
            await context.SetMemoryProfileAsync("current", Second, token);
            IChatClient original = await context.CreateChatClientFromStoreAsync("current", token);
            await using var originalOwner = (IAsyncDisposable)original;
            Assert.Empty(server.Requests);

            var agent = new ChatClientAgent(original, instructions: "Use the fixture response.");
            var text = new StringBuilder();
            await using (var updates = agent.RunStreamingAsync("Synthetic user text", cancellationToken: token).GetAsyncEnumerator(token))
            {
                Assert.True(await updates.MoveNextAsync());
                text.Append(updates.Current.Text);
                Assert.Equal("Hel", text.ToString());
                Task<bool> waiting = updates.MoveNextAsync().AsTask();
                await paused.Reading.Task.WaitAsync(token);
                Assert.False(waiting.IsCompleted);
                try
                {
                    ChatProfile edited = await context.SaveProfileAsync("current", Second, initial.Revision, token);
                    Assert.Equal(initial.Revision + 1, edited.Revision);
                    IChatClient newer = await context.CreateChatClientFromStoreAsync("current", token);
                    await using var newerOwner = (IAsyncDisposable)newer;
                    AgentResponse result = await new ChatClientAgent(newer).RunAsync("Other synthetic text", cancellationToken: token);
                    Assert.Equal("Hello", result.Text);
                    Assert.Empty(server.Disposals);
                    Assert.False(waiting.IsCompleted);
                }
                finally
                {
                    paused.Continue.TrySetResult();
                }

                for (bool hasUpdate = await waiting; hasUpdate; hasUpdate = await updates.MoveNextAsync())
                    text.Append(updates.Current.Text);
            }

            Assert.Equal("Hello", text.ToString());
            Assert.Single(server.Disposals);
            original.Dispose();
            await originalOwner.DisposeAsync();
            Assert.Equal(2, server.Disposals.Count);

            Assert.Collection(server.Requests,
                request => CheckRequest(request, "primary.example", "primary", true),
                request => CheckRequest(request, "secondary.example", "secondary", false));
            var missing = await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientFromStoreAsync("absent", token));
            Assert.Equal(OdAiErrorKind.ProfileNotFound, missing.Kind);
            Assert.Equal(2, server.Requests.Count);
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".lock");
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Abandoning_a_maf_stream_releases_its_reader_without_retry(bool cancel)
    {
        var paused = new PausedStream(TestServer.Fragment + "\n", TestServer.Final + "\n");
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(paused)) };
        var diagnostics = new ConcurrentQueue<OdAiEvent>();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);

        await using (var context = await server.OpenAsync(new()
        {
            EventSink = (item, _) =>
            {
                diagnostics.Enqueue(item);
                return ValueTask.CompletedTask;
            }
        }))
        {
            await context.SetMemoryProfileAsync("stream", First, deadline.Token);
            IChatClient client = await context.CreateChatClientAsync("stream", deadline.Token);
            await using var owner = (IAsyncDisposable)client;
            var agent = new ChatClientAgent(client);
            await using (var updates = agent.RunStreamingAsync("Synthetic user text", cancellationToken: caller.Token).GetAsyncEnumerator(caller.Token))
            {
                Assert.True(await updates.MoveNextAsync());
                Assert.Equal("Hel", updates.Current.Text);
                if (cancel)
                {
                    Task<bool> waiting = updates.MoveNextAsync().AsTask();
                    await paused.Reading.Task.WaitAsync(deadline.Token);
                    caller.Cancel();
                    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting.WaitAsync(deadline.Token));
                    await paused.CancellationObserved.Task.WaitAsync(deadline.Token);
                }
            }

            Assert.Empty(server.Disposals);
            client.Dispose();
            await owner.DisposeAsync();
            Assert.Single(server.Disposals);
        }

        Assert.Single(server.Requests);
        var inference = diagnostics.Where(item => item.Operation == OdAiOperation.Inference).ToArray();
        Assert.Equal(new[] { OdAiStage.Started, OdAiStage.FirstVisibleText, cancel ? OdAiStage.Cancelled : OdAiStage.Interrupted },
            inference.Select(item => item.Stage));
    }

    [Fact]
    public async Task Capabilities_distinguish_supported_unsupported_and_unknown_without_traffic()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        var ollama = await context.GetChatCapabilitiesAsync(First);
        var compatible = await context.GetChatCapabilitiesAsync(new ChatTarget(ChatProvider.OpenAiCompatible, "manual")
        {
            Endpoint = new("https://compatible.example/v1/")
        });

        Assert.Equal(CapabilityStatus.Supported, ollama.Streaming.Status);
        Assert.Equal(CapabilityStatus.Unsupported, ollama.StructuredOutput.Status);
        Assert.Equal(CapabilityStatus.Unknown, compatible.Chat.Status);
        Assert.All(new[] { ollama.Streaming, ollama.StructuredOutput, compatible.Chat }, result => Assert.NotEmpty(result.Provenance));
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData("different-alias", 1)]
    [InlineData("requested", 0)]
    public async Task Inconsistent_store_results_do_not_silently_select_a_target(string returnedAlias, long revision)
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new() { ProfileStore = new InconsistentStore(new(returnedAlias, revision, Second)) });
        var load = await Assert.ThrowsAsync<OdAiException>(() => context.LoadProfileAsync("requested"));
        Assert.Equal(OdAiErrorKind.InvalidProfileStore, load.Kind);
        var acquire = await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientFromStoreAsync("requested"));
        Assert.Equal(OdAiErrorKind.InvalidProfileStore, acquire.Kind);
        Assert.Empty(server.Requests);
        Assert.Empty(server.Disposals);
    }

    private static void CheckRequest(TestServer.ObservedRequest request, string host, string model, bool streaming)
    {
        Assert.Equal(host, request.Uri.Host);
        Assert.Equal("/api/chat", request.Uri.AbsolutePath);
        Assert.Equal(model, request.Json().GetProperty("model").GetString());
        Assert.Equal(streaming, request.Json().GetProperty("stream").GetBoolean());
    }

    private sealed class InconsistentStore(ChatProfile result) : IChatProfileStore
    {
        public Task<ChatProfile?> LoadAsync(string alias, CancellationToken cancellationToken = default) => Task.FromResult<ChatProfile?>(result);

        public Task<ChatProfile> SaveAsync(string alias, ChatTarget target, long? expectedRevision, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("The fixture is read-only.");
    }
}
