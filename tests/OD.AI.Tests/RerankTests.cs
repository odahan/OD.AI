using System.Collections.Concurrent;
using System.Net;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Qualifies Cohere Rerank v2 against synthetic responses.</summary>
public sealed class RerankTests
{
    private const string Query = "How do I get a duplicate payment refunded?";
    private const string TopTwo = """
        {"results":[{"index":2,"relevance_score":0.93},{"index":0,"relevance_score":0.61}],"meta":{"api_version":{"version":"2"}}}
        """;
    private const string All = """
        {"results":[{"index":2,"relevance_score":0.93},{"index":0,"relevance_score":0.61},{"index":1,"relevance_score":0.02}]}
        """;
    private static readonly ChatTarget Cohere = new(ChatProvider.Cohere, "rerank-v5.0-fast")
    {
        Authentication = ChatAuthentication.ApiKey,
        CredentialReference = "cohere-fixture"
    };
    private static readonly RerankDocument[] Candidates =
    [
        new("invoice", "Information about your invoice."),
        new("password", "Reset your password."),
        new("refund", "Request a refund for a duplicate payment.")
    ];

    [Fact]
    public async Task Provider_order_scores_and_original_ids_survive_the_wire_mapping()
    {
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(TestServer.Json(
                request.Json().TryGetProperty("top_n", out var topN) && topN.GetInt32() == 2 ? TopTwo : All))
        };
        int resolutions = 0;
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) =>
            {
                Assert.Equal(Cohere.CredentialReference, reference);
                Interlocked.Increment(ref resolutions);
                return FixtureKey(reference);
            }
        });

        Assert.Equal(CapabilityStatus.Supported, (await context.GetRerankCapabilityAsync(Cohere)).Status);
        await using var client = await context.CreateRerankClientAsync(Cohere);
        Assert.Empty(server.Requests);
        Assert.Equal(0, resolutions);

        Assert.Equal([new RerankedDocument("refund", 0.93), new("invoice", 0.61)],
            await client.RerankAsync(Query, Candidates, 2));
        Assert.Equal(new[] { "refund", "invoice", "password" },
            (await client.RerankAsync(Query, Candidates)).Select(result => result.Id));
        Assert.Equal(3, (await client.RerankAsync(Query, Candidates, 100)).Count);

        TestServer.ObservedRequest[] requests = server.Requests.ToArray();
        Assert.Equal(3, requests.Length);
        Assert.Equal(3, resolutions);
        foreach (var request in requests)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://api.cohere.com/v2/rerank", request.Uri.AbsoluteUri);
            Assert.Equal("Bearer cohere-fixture", request.Authorization);
            var json = request.Json();
            Assert.Equal(Cohere.Model, json.GetProperty("model").GetString());
            Assert.Equal(Query, json.GetProperty("query").GetString());
            Assert.Equal(Candidates.Select(document => document.Text),
                json.GetProperty("documents").EnumerateArray().Select(value => value.GetString()));
            Assert.False(json.TryGetProperty("ids", out _));
        }
        Assert.Equal(2, requests[0].Json().GetProperty("top_n").GetInt32());
        Assert.False(requests[1].Json().TryGetProperty("top_n", out _));
        Assert.Equal(3, requests[2].Json().GetProperty("top_n").GetInt32());
    }

    [Fact]
    public async Task Explicit_memory_and_persistent_targets_use_their_own_models_and_keys()
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(TopTwo)) };
        string directory = Directory.CreateTempSubdirectory("odai-rerank-").FullName;
        var options = new OdAiOptions
        {
            ProfileStore = new JsonChatProfileStore(Path.Combine(directory, "profiles.json")),
            CredentialResolver = (reference, _) => FixtureKey(reference)
        };

        try
        {
            await using (var writer = await server.OpenAsync(options))
                await writer.SaveProfileAsync("search", Cohere);

            await using var context = await server.OpenAsync(options);
            await context.SetMemoryProfileAsync("search", Cohere with { Model = "rerank-v5.0-pro", CredentialReference = "memory-key" });
            await using var memory = await context.CreateRerankClientAsync("search");
            await using var persisted = await context.CreateRerankClientFromStoreAsync("search");
            await context.SetMemoryProfileAsync("search", Cohere);
            Assert.Empty(server.Requests);

            Assert.Equal("refund", (await memory.RerankAsync(Query, Candidates, 2))[0].Id);
            Assert.Equal("refund", (await persisted.RerankAsync(Query, Candidates, 2))[0].Id);
            TestServer.ObservedRequest[] requests = server.Requests.ToArray();
            Assert.Equal("rerank-v5.0-pro", requests[0].Json().GetProperty("model").GetString());
            Assert.Equal("Bearer memory-key", requests[0].Authorization);
            Assert.Equal("rerank-v5.0-fast", requests[1].Json().GetProperty("model").GetString());
            Assert.Equal("Bearer cohere-fixture", requests[1].Authorization);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Empty_and_invalid_inputs_do_not_leave_the_client()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new() { CredentialResolver = (_, _) => throw new InvalidOperationException() });
        await using var client = await context.CreateRerankClientAsync(Cohere);

        Assert.Empty(await client.RerankAsync(Query, []));
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => client.RerankAsync(Query, null!))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => client.RerankAsync(Query, Candidates, 0))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => client.RerankAsync(Query, [Candidates[0], Candidates[0]]))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => client.RerankAsync("", Candidates))).Kind);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Provider_and_credential_configuration_prevent_misdirected_requests()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(null)
        });
        var other = new ChatTarget(ChatProvider.Ollama, "some-model");
        Assert.Equal(CapabilityStatus.Unsupported, (await context.GetRerankCapabilityAsync(other)).Status);
        Assert.Equal(CapabilityStatus.Unsupported, (await context.GetChatCapabilitiesAsync(Cohere)).Chat.Status);
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateRerankClientAsync(other))).Kind);
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync(Cohere))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateRerankClientAsync(
                Cohere with { Endpoint = new Uri("https://example.test/") }))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateRerankClientAsync(
                Cohere with { Authentication = ChatAuthentication.None, CredentialReference = null }))).Kind);
        await using var client = await context.CreateRerankClientAsync(Cohere);
        Assert.Equal(OdAiErrorKind.CredentialUnavailable,
            (await Assert.ThrowsAsync<OdAiException>(() => client.RerankAsync(Query, Candidates))).Kind);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData("""{"results":[{"index":2,"relevance_score":0.93},{"index":2,"relevance_score":0.61}]}""", 2)]
    [InlineData("""{"results":[{"index":3,"relevance_score":0.93}]}""", 2)]
    [InlineData("""{"results":[{"index":1,"relevance_score":1.01}]}""", 2)]
    [InlineData("""{"results":[{"index":1,"relevance_score":1e999}]}""", 2)]
    [InlineData("""{"results":[{"index":1,"relevance_score":"0.4"}]}""", 2)]
    [InlineData("""{"results":[{"index":2,"relevance_score":0.93}]}""", null)]
    [InlineData(TopTwo, 1)]
    [InlineData("{}", 2)]
    [InlineData("{", 2)]
    public async Task Bad_provider_results_are_rejected(string body, int? limit)
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(body)) };
        await using var context = await server.OpenAsync(new() { CredentialResolver = (reference, _) => FixtureKey(reference) });
        await using var client = await context.CreateRerankClientAsync(Cohere);
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => client.RerankAsync(Query, Candidates, limit))).Kind);
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, OdAiErrorKind.AccessDenied)]
    [InlineData((HttpStatusCode)498, OdAiErrorKind.AccessDenied)]
    [InlineData(HttpStatusCode.TooManyRequests, OdAiErrorKind.RateLimited)]
    public async Task Provider_errors_are_classified_without_retries_or_response_details(HttpStatusCode status, OdAiErrorKind kind)
    {
        const string privateResponse = "private provider details";
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(privateResponse, status)) };
        await using var context = await server.OpenAsync(new() { CredentialResolver = (reference, _) => FixtureKey(reference) });
        await using var client = await context.CreateRerankClientAsync(Cohere);
        var error = await Assert.ThrowsAsync<OdAiException>(() => client.RerankAsync(Query, Candidates));
        Assert.Equal(kind, error.Kind);
        Assert.Equal(status, error.StatusCode);
        Assert.DoesNotContain(privateResponse, error.Message, StringComparison.Ordinal);
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Cancellation_during_response_read_reaches_the_transport_and_diagnostics()
    {
        var events = new ConcurrentQueue<OdAiEvent>();
        using var response = new PausedStream("{", "}");
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(response)) };
        await using (var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) => FixtureKey(reference),
            EventSink = (value, _) =>
            {
                events.Enqueue(value);
                return ValueTask.CompletedTask;
            }
        }))
        {
            await using var client = await context.CreateRerankClientAsync(Cohere);
            using var cancellation = new CancellationTokenSource();
            Task<IReadOnlyList<RerankedDocument>> result = client.RerankAsync(Query, Candidates, cancellationToken: cancellation.Token);
            await response.Reading.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await cancellation.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result);
            Assert.True(response.CancellationObserved.Task.IsCompletedSuccessfully);
        }

        OdAiEvent[] operation = events.Where(value => value.Operation == OdAiOperation.Rerank).ToArray();
        Assert.Equal(new[] { OdAiStage.Started, OdAiStage.Cancelled }, operation.Select(value => value.Stage));
        Assert.Equal(operation[0].OperationId, operation[1].OperationId);
        Assert.Equal(OdAiErrorKind.Cancelled, operation[1].Error);
        Assert.Single(server.Disposals);
    }

    private static ValueTask<OdAiCredential?> FixtureKey(string reference) =>
        ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, reference));
}
