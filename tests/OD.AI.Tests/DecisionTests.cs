using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Qualifies the System One contract with synthetic TypeSafe and Ollama transports.</summary>
public sealed class DecisionTests
{
    private const string State = "I was charged twice. Please refund the extra payment.";
    private const string ChoiceQuestion = "Which team should handle the ticket?";
    private const string BinaryQuestion = "Is the customer requesting a refund?";
    private const string ScoreQuestion = "How soon should the team respond?";
    private const string Choice = """
        {"type":"choice","choice":"billing","probabilities":{"billing":0.97,"technical":0.03},"confidence":0.81}
        """;
    private const string Binary = """{"type":"noul","noul":0.98}""";
    private const string Score = """
        {"type":"score","score":1.7,"legend":{"0":"Routine","1":"Soon","2":"Immediate"},
         "probabilities":{"2":0.8,"0":0.1,"1":0.1},"confidence":0.55}
        """;
    private static readonly ChatTarget Ollama = new(ChatProvider.Ollama, "nimble");
    private static readonly ChatTarget TypeSafe = new(ChatProvider.TypeSafe, "jev-latest")
    {
        Authentication = ChatAuthentication.ApiKey,
        CredentialReference = "typesafe-fixture"
    };
    private static readonly Dictionary<string, string> Options = new()
    {
        ["billing"] = "Payments and refunds",
        ["technical"] = "Software problems"
    };
    private static readonly string[] Levels = ["Routine", "Soon", "Immediate"];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Both_providers_return_three_typed_results(bool useTypeSafe)
    {
        ChatTarget target = useTypeSafe ? TypeSafe : Ollama;
        string returnedModel = useTypeSafe ? "jev-1.14.0" : "nimble";
        var server = new TestServer
        {
            Reply = (request, _) =>
            {
                string answer = request.Json().GetProperty("questions").GetProperty("decision").GetProperty("type").GetString() switch
                {
                    "choice" => Choice,
                    "noul" => Binary,
                    "score" => Score,
                    _ => throw new InvalidOperationException("Unexpected question type.")
                };
                return Task.FromResult(TestServer.Json(Response(returnedModel, answer)));
            }
        };
        int resolutions = 0;
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) =>
            {
                Assert.Equal(TypeSafe.CredentialReference, reference);
                Interlocked.Increment(ref resolutions);
                return ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, "synthetic-decision-key"));
            }
        });
        CapabilityAssessment capability = await context.GetDecisionCapabilityAsync(target);
        Assert.Equal(useTypeSafe ? CapabilityStatus.Supported : CapabilityStatus.Unknown, capability.Status);
        await using var client = await context.CreateDecisionClientAsync(target);
        Assert.Empty(server.Requests);
        Assert.Equal(0, resolutions);

        Task<ChoiceDecision> choiceTask = client.ChooseAsync(State, ChoiceQuestion, Options);
        Task<BinaryDecision> binaryTask = client.AskBinaryAsync(State, BinaryQuestion);
        Task<ScoreDecision> scoreTask = client.ScoreAsync(State, ScoreQuestion, Levels);
        await Task.WhenAll(choiceTask, binaryTask, scoreTask);

        ChoiceDecision choice = await choiceTask;
        Assert.Equal(returnedModel, choice.Model);
        Assert.Equal("billing", choice.Option);
        Assert.Equal(0.97, choice.Probabilities["billing"]);
        Assert.Equal(0.81, choice.Confidence);
        Assert.Equal(new BinaryDecision(returnedModel, 0.98), await binaryTask);
        ScoreDecision score = await scoreTask;
        Assert.Equal(returnedModel, score.Model);
        Assert.Equal(1.7, score.Score);
        Assert.Equal(new[] { 0.1, 0.1, 0.8 }, score.Probabilities);
        Assert.Equal(0.55, score.Confidence);
        Assert.Equal(useTypeSafe ? 3 : 0, resolutions);

        Assert.Equal(3, server.Requests.Count);
        var questions = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var request in server.Requests)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(useTypeSafe ? "https://api.typesafe.ai/v1/systemone" : "http://127.0.0.1:11434/v1/systemone",
                request.Uri.AbsoluteUri);
            Assert.Equal(useTypeSafe ? "Bearer synthetic-decision-key" : null, request.Authorization);
            JsonElement payload = request.Json();
            Assert.Equal(target.Model, payload.GetProperty("model").GetString());
            Assert.Equal(State, payload.GetProperty("state").GetString());
            Assert.False(payload.TryGetProperty("keep_alive", out _));
            JsonElement question = payload.GetProperty("questions").GetProperty("decision");
            questions.Add(question.GetProperty("type").GetString()!, question);
        }

        Assert.Equal(ChoiceQuestion, questions["choice"].GetProperty("instructions").GetString());
        Assert.Equal(Options["billing"], questions["choice"].GetProperty("criteria").GetProperty("billing").GetString());
        Assert.Equal(BinaryQuestion, questions["noul"].GetProperty("instructions").GetString());
        Assert.False(questions["noul"].TryGetProperty("criteria", out _));
        Assert.Equal(ScoreQuestion, questions["score"].GetProperty("instructions").GetString());
        Assert.Equal(Levels, questions["score"].GetProperty("criteria").EnumerateArray().Select(level => level.GetString()));
    }

    [Fact]
    public async Task Memory_and_persisted_profiles_keep_their_destinations_and_credential_references()
    {
        string directory = Directory.CreateTempSubdirectory("odai-decisions-").FullName;
        string path = Path.Combine(directory, "profiles.json");
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(TestServer.Json(Response(request.Json().GetProperty("model").GetString()!, Binary)))
        };
        var options = new OdAiOptions
        {
            ProfileStore = new JsonChatProfileStore(path),
            CredentialResolver = (reference, _) => ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, reference))
        };
        try
        {
            await using (var writer = await server.OpenAsync(options))
                await writer.SaveProfileAsync("refund-review", TypeSafe);

            await using var context = await server.OpenAsync(options);
            await context.SetMemoryProfileAsync("refund-review", Ollama with { Endpoint = new("http://localhost:12345/proxy/") });
            await using var local = await context.CreateDecisionClientAsync("refund-review");
            await using var cloud = await context.CreateDecisionClientFromStoreAsync("refund-review");
            await context.SetMemoryProfileAsync("refund-review", TypeSafe);
            Assert.Empty(server.Requests);

            Assert.Equal("nimble", (await local.AskBinaryAsync(State, BinaryQuestion)).Model);
            Assert.Equal("jev-latest", (await cloud.AskBinaryAsync(State, BinaryQuestion)).Model);
            TestServer.ObservedRequest[] requests = server.Requests.ToArray();
            Assert.Equal("http://127.0.0.1:12345/proxy/v1/systemone", requests[0].Uri.AbsoluteUri);
            Assert.Null(requests[0].Authorization);
            Assert.Equal("https://api.typesafe.ai/v1/systemone", requests[1].Uri.AbsoluteUri);
            Assert.Equal("Bearer typesafe-fixture", requests[1].Authorization);
            Assert.DoesNotContain("Bearer", await File.ReadAllTextAsync(path), StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Invalid_targets_and_inputs_do_not_send_requests()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        ChatTarget compatible = new(ChatProvider.OpenAiCompatible, "unrelated") { Endpoint = new("https://example.test/v1/") };
        Assert.Equal(CapabilityStatus.Unsupported, (await context.GetDecisionCapabilityAsync(compatible)).Status);
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateDecisionClientAsync(compatible))).Kind);
        Assert.Equal(CapabilityStatus.Unsupported, (await context.GetChatCapabilitiesAsync(TypeSafe)).Chat.Status);
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync(TypeSafe))).Kind);
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() =>
                context.CreateEmbeddingGeneratorAsync(new(ChatProvider.TypeSafe, "jev-latest")))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateDecisionClientAsync(TypeSafe))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateDecisionClientAsync(
                TypeSafe with { Endpoint = new("https://example.test/") }))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateDecisionClientAsync(
                TypeSafe with { Authentication = ChatAuthentication.None, CredentialReference = null }))).Kind);

        await using var client = await context.CreateDecisionClientAsync(Ollama);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => client.ChooseAsync(State, ChoiceQuestion, null!))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => client.ScoreAsync(State, ScoreQuestion, null!))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => client.ScoreAsync(State, ScoreQuestion, ["Only one"]))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => client.AskBinaryAsync(State, ""))).Kind);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData("404 page not found", HttpStatusCode.NotFound, OdAiErrorKind.CapabilityUnsupported)]
    [InlineData("""{"error":"model 'nimble' not found"}""", HttpStatusCode.NotFound, OdAiErrorKind.ModelNotFound)]
    [InlineData("""{"error":"model \"nimble\" does not support System One scoring"}""", HttpStatusCode.BadRequest, OdAiErrorKind.CapabilityUnsupported)]
    [InlineData("""{"error":"private provider details"}""", HttpStatusCode.Forbidden, OdAiErrorKind.AccessDenied)]
    [InlineData("""{"error":"private provider details"}""", HttpStatusCode.PaymentRequired, OdAiErrorKind.QuotaExceeded)]
    public async Task Http_failures_are_classified_without_exposing_provider_content(string body, HttpStatusCode status, OdAiErrorKind kind)
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(body, status)) };
        await using var context = await server.OpenAsync();
        await using var client = await context.CreateDecisionClientAsync(Ollama);

        var error = await Assert.ThrowsAsync<OdAiException>(() => client.AskBinaryAsync(State, BinaryQuestion));
        Assert.Equal(kind, error.Kind);
        Assert.Equal(status, error.StatusCode);
        Assert.DoesNotContain(body, error.Message, StringComparison.Ordinal);
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Provider_rejection_does_not_fall_back_to_another_provider()
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json("private provider details", HttpStatusCode.Unauthorized)) };
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, "synthetic-secret"))
        });
        await using var client = await context.CreateDecisionClientAsync(TypeSafe);
        var error = await Assert.ThrowsAsync<OdAiException>(() => client.AskBinaryAsync(State, BinaryQuestion));
        Assert.Equal(OdAiErrorKind.AccessDenied, error.Kind);
        Assert.Equal("api.typesafe.ai", Assert.Single(server.Requests).Uri.Host);
        Assert.DoesNotContain("private provider details", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_option_and_incompatible_answer_shapes_are_rejected()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        await using var client = await context.CreateDecisionClientAsync(Ollama);

        server.Reply = (_, _) => Task.FromResult(TestServer.Json(Response("nimble", Choice.Replace("billing", "unknown", StringComparison.Ordinal))));
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => client.ChooseAsync(State, ChoiceQuestion, Options))).Kind);

        server.Reply = (_, _) => Task.FromResult(TestServer.Json(Response("nimble", Choice)));
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => client.AskBinaryAsync(State, BinaryQuestion))).Kind);

        server.Reply = (_, _) => Task.FromResult(TestServer.Json(Response("nimble", Score.Replace("1.7", "3.1", StringComparison.Ordinal))));
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => client.ScoreAsync(State, ScoreQuestion, Levels))).Kind);

        server.Reply = (_, _) => Task.FromResult(TestServer.Json("{"));
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => client.AskBinaryAsync(State, BinaryQuestion))).Kind);
    }

    [Fact]
    public async Task Cancellation_timeout_and_disposal_interrupt_response_reads_and_report_distinct_outcomes()
    {
        var events = new ConcurrentQueue<OdAiEvent>();
        using var callerStream = new PausedStream("{", "}");
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Stream(callerStream)) };
        await using (var context = await server.OpenAsync(new()
        {
            EventSink = (value, _) =>
            {
                events.Enqueue(value);
                return ValueTask.CompletedTask;
            }
        }))
        {
            await using var client = await context.CreateDecisionClientAsync(Ollama);
            using var cancellation = new CancellationTokenSource();
            Task<BinaryDecision> cancelled = client.AskBinaryAsync(State, BinaryQuestion, cancellation.Token);
            await callerStream.Reading.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await cancellation.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
            Assert.True(callerStream.CancellationObserved.Task.IsCompletedSuccessfully);

            using var deadlineStream = new PausedStream("{", "}");
            server.Reply = (_, _) => Task.FromResult(TestServer.Stream(deadlineStream));
            await using var shortLived = await context.CreateDecisionClientAsync(Ollama with { RequestTimeout = TimeSpan.FromSeconds(1) });
            Task<BinaryDecision> expired = shortLived.AskBinaryAsync(State, BinaryQuestion);
            await deadlineStream.Reading.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(OdAiErrorKind.Timeout, (await Assert.ThrowsAsync<OdAiException>(() => expired)).Kind);
            Assert.True(deadlineStream.CancellationObserved.Task.IsCompletedSuccessfully);

            using var disposalStream = new PausedStream("{", "}");
            server.Reply = (_, _) => Task.FromResult(TestServer.Stream(disposalStream));
            Task<BinaryDecision> interrupted = client.AskBinaryAsync(State, BinaryQuestion);
            await disposalStream.Reading.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await client.DisposeAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => interrupted);
            Assert.True(disposalStream.CancellationObserved.Task.IsCompletedSuccessfully);
        }

        Assert.Equal(2, server.Disposals.Count);
        var attempts = events.Where(value => value.Operation == OdAiOperation.Decide).GroupBy(value => value.OperationId).ToArray();
        Assert.Equal(3, attempts.Length);
        Assert.All(attempts, attempt => Assert.Equal(OdAiStage.Started, attempt.First().Stage));
        Assert.Equal(new[] { OdAiStage.Cancelled, OdAiStage.TimedOut, OdAiStage.Cancelled },
            attempts.Select(attempt => attempt.Last().Stage));
    }

    private static string Response(string model, string answer) =>
        $$$"""{"model":"{{{model}}}","answers":{"decision":{{{answer}}}},"usage":{"input_tokens":42,"output_tokens":1}}""";
}
