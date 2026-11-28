using System.Net;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Qualifies explicit administration through a synthetic Ollama 0.40.18 transport.</summary>
public sealed class OllamaAdministrationTests
{
    private const string Model = "fixture:latest";
    private const string Digest = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string OtherDigest = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
    private const string Empty = """{"models":[]}""";
    private const string Installed = """{"models":[{"name":"fixture:latest","model":"fixture:latest","digest":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","size":1000}]}""";
    private const string Resident = """{"models":[{"name":"fixture:latest","model":"registry.ollama.ai/library/fixture:latest","digest":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","size":2048,"size_vram":1024,"context_length":4096,"expires_at":"2026-11-26T08:30:00Z"}]}""";
    private const string Show = """{"model_info":{"general.architecture":"llama","llama.context_length":8192},"capabilities":["completion"]}""";
    private const string Loaded = """{"model":"fixture:latest","done":true,"done_reason":"load","response":""}""";
    private const string Unloaded = """{"model":"fixture:latest","done":true,"done_reason":"unload","response":""}""";
    private static readonly ChatTarget Target = new(ChatProvider.Ollama, Model);

    [Fact]
    public async Task Inspection_reports_installed_resident_and_optional_metadata_separately()
    {
        bool running = false;
        var server = Server(request => TestServer.Json(request.Uri.AbsolutePath switch
        {
            "/api/version" => """{"version":"0.40.18"}""",
            "/api/tags" => Installed,
            "/api/ps" => running ? Resident : Empty,
            "/api/show" => Show,
            _ => throw new InvalidOperationException()
        }));
        var before = DateTimeOffset.UtcNow;
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target);
        Assert.Empty(server.Requests);
        Assert.Equal(CapabilityStatus.Unsupported, admin.Capabilities.SharedEngineIsolation.Status);
        Assert.Equal("0.40.18", await admin.GetEngineVersionAsync());
        OllamaModelInspection first = await admin.InspectAsync();
        Assert.Equal(OllamaModelPresence.Present, first.Observation.Installed);
        Assert.Equal(OllamaModelPresence.Absent, first.Observation.Resident);
        Assert.Equal(Digest, Assert.Single(first.Observation.Inventory.Installed.Models!).Digest);
        Assert.Equal(8192, first.Details!.ModelInfo!.Value.GetProperty("llama.context_length").GetInt32());
        Assert.Equal("/api/show", first.Details.Source.AbsolutePath);
        running = true;
        var inventory = await admin.GetInventoryAsync();
        var runner = Assert.Single(inventory.Resident.Models!);
        Assert.Equal(2048, runner.SizeBytes);
        Assert.Equal(1024, runner.VramBytes);
        Assert.Equal(4096, runner.ContextLength);
        Assert.Equal(DateTimeOffset.Parse("2026-11-26T08:30:00Z"), runner.ExpiresAt);
        Assert.Equal("/api/tags", inventory.Installed.Source.AbsolutePath);
        Assert.Equal("/api/ps", inventory.Resident.Source.AbsolutePath);
        Assert.InRange(inventory.Resident.ObservedAt, before, DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Unavailable_inventory_is_unknown_and_blocks_changes()
    {
        var server = Server(request => request.Uri.AbsolutePath switch
        {
            "/api/tags" => TestServer.Json(Empty),
            "/api/ps" => TestServer.Json("", HttpStatusCode.NotFound),
            _ => throw new InvalidOperationException()
        });
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target, Allow);
        OllamaModelObservation observation = (await admin.InspectAsync()).Observation;
        Assert.Equal(OllamaModelPresence.Absent, observation.Installed);
        Assert.Equal(OllamaModelPresence.Unknown, observation.Resident);
        Assert.Null(observation.Inventory.Resident.Models);
        await Error(admin.PullAsync(), OdAiErrorKind.CapabilityUnsupported);
        Assert.All(server.Requests, request => Assert.Equal(HttpMethod.Get, request.Method));
    }

    [Fact]
    public async Task Protected_models_and_read_only_clients_cannot_mutate_the_engine()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        await using var readOnly = await context.CreateOllamaModelAdministratorAsync(Target);
        OllamaMutationRequest? authorization = null;
        await using var protectedModel = await context.CreateOllamaModelAdministratorAsync(Target, (request, _) =>
        {
            authorization = request;
            return ValueTask.FromResult(false);
        });
        await Error(readOnly.PullAsync(), OdAiErrorKind.AccessDenied);
        await Error(protectedModel.UnloadAsync(), OdAiErrorKind.AccessDenied);
        Assert.Equal(OllamaModelOperation.Unload, authorization!.Operation);
        Assert.Equal(Model, authorization.Model);
        Assert.Equal(new Uri("http://127.0.0.1:11434/"), authorization.Endpoint);
        Assert.Equal(CapabilityStatus.Unsupported, authorization.SharedEngineIsolation.Status);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Profile_switch_and_chat_disposal_do_not_change_residence()
    {
        var server = Server(request => TestServer.Json(request.Uri.AbsolutePath switch
        {
            "/api/chat" => TestServer.Full,
            "/api/tags" => Installed,
            "/api/ps" => Resident,
            _ => throw new InvalidOperationException()
        }));
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target);
        await context.SetMemoryProfileAsync("chat", Target);
        IChatClient first = await context.CreateChatClientAsync("chat");
        await context.SetMemoryProfileAsync("chat", Target with { Model = "other:latest" });
        IChatClient second = await context.CreateChatClientAsync("chat");
        Assert.Equal("Hello", (await first.GetResponseAsync(TestServer.Messages)).Text);
        Assert.Equal("Hello", (await second.GetResponseAsync(TestServer.Messages)).Text);
        await ((IAsyncDisposable)first).DisposeAsync();
        await ((IAsyncDisposable)second).DisposeAsync();
        Assert.Single((await admin.GetInventoryAsync()).Resident.Models!);
        Assert.Equal(new[] { "/api/chat", "/api/chat", "/api/tags", "/api/ps" }, server.Requests.Select(x => x.Uri.AbsolutePath));
        Assert.Equal(Model, server.Requests.First().Json().GetProperty("model").GetString());
        Assert.Equal("other:latest", server.Requests.Skip(1).First().Json().GetProperty("model").GetString());
    }

    [Fact]
    public async Task Load_and_unload_map_explicit_options_and_observe_the_effect()
    {
        bool resident = false;
        var authorizations = new List<OllamaMutationRequest>();
        var server = Server(request =>
        {
            if (request.Uri.AbsolutePath == "/api/generate")
            {
                resident = request.Json().GetProperty("keep_alive").GetInt32() != 0;
                return TestServer.Json(resident ? Loaded : Unloaded);
            }
            return TestServer.Json(request.Uri.AbsolutePath switch
            {
                "/api/tags" => Installed, "/api/ps" => resident ? Resident : Empty, "/api/show" => Show,
                _ => throw new InvalidOperationException()
            });
        });
        await using var context = await server.OpenAsync();
        var target = Target with { Defaults = new ChatOptions { Temperature = 0.3f, MaxOutputTokens = 32 } };
        await using var admin = await context.CreateOllamaModelAdministratorAsync(target, (request, _) =>
        {
            authorizations.Add(request);
            return ValueTask.FromResult(true);
        });
        var options = new OllamaLoadOptions(4096, TimeSpan.FromMinutes(2));
        var loaded = await admin.LoadAsync(options, "sha256:" + Digest);
        var unloaded = await admin.UnloadAsync(Digest);
        Assert.True(loaded.DesiredStateObserved);
        Assert.True(unloaded.DesiredStateObserved);
        Assert.Equal(OllamaModelPresence.Present, loaded.Observation.Resident);
        Assert.Equal(OllamaModelPresence.Absent, unloaded.Observation.Resident);
        Assert.Equal(options, authorizations[0].LoadOptions);
        Assert.Equal(Digest, authorizations[0].ExpectedDigest);
        Assert.Equal(OllamaModelOperation.Unload, authorizations[1].Operation);
        var changes = server.Requests.Where(r => r.Uri.AbsolutePath == "/api/generate").Select(r => r.Json()).ToArray();
        Assert.Equal(2, changes.Length);
        Assert.Equal("", changes[0].GetProperty("prompt").GetString());
        Assert.False(changes[0].GetProperty("stream").GetBoolean());
        Assert.Equal(120, changes[0].GetProperty("keep_alive").GetInt32());
        Assert.Equal(4096, changes[0].GetProperty("options").GetProperty("num_ctx").GetInt32());
        Assert.Single(changes[0].GetProperty("options").EnumerateObject());
        Assert.Equal(0, changes[1].GetProperty("keep_alive").GetInt32());
        Assert.False(changes[1].TryGetProperty("options", out _));
    }

    [Fact]
    public async Task Mismatched_and_remote_models_are_rejected_before_residency_changes()
    {
        string list = Resident.Replace(Digest, OtherDigest, StringComparison.Ordinal);
        var server = Server(request => TestServer.Json(request.Uri.AbsolutePath switch
        {
            "/api/tags" => Installed,
            "/api/ps" => list,
            "/api/show" => """{"remote_model":"sample-cloud","remote_host":"https://ollama.com","capabilities":["completion"]}""",
            _ => throw new InvalidOperationException()
        }));
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target, Allow);
        await Error(admin.UnloadAsync(), OdAiErrorKind.ModelIdentityMismatch);
        list = Empty;
        await Error(admin.LoadAsync(expectedDigest: OtherDigest), OdAiErrorKind.ModelIdentityMismatch);
        await Error(admin.LoadAsync(), OdAiErrorKind.CapabilityUnsupported);
        Assert.DoesNotContain(server.Requests, request => request.Uri.AbsolutePath == "/api/generate");
    }

    [Fact]
    public async Task Pull_reports_layer_progress_then_attests_the_selected_tag()
    {
        bool downloaded = false;
        var progress = new InlineProgress();
        var server = Server(request =>
        {
            if (request.Uri.AbsolutePath == "/api/pull")
            {
                downloaded = true;
                return TestServer.Stream("""{"status":"pulling layer","digest":"sha256:layer","total":100,"completed":42}""",
                    """{"status":"success"}""");
            }
            return TestServer.Json(request.Uri.AbsolutePath == "/api/tags" && downloaded ? Installed : Empty);
        });
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target, Allow);
        var result = await admin.PullAsync(progress, Digest);
        Assert.True(result.DesiredStateObserved);
        Assert.Equal(OllamaModelPresence.Present, result.Observation.Installed);
        Assert.Equal(OllamaModelPresence.Absent, result.Observation.Resident);
        Assert.Equal(new OllamaPullProgress("pulling layer", "sha256:layer", 100, 42), progress.Updates[0]);
        Assert.Equal("success", progress.Updates[1].Status);
        var request = Assert.Single(server.Requests, r => r.Uri.AbsolutePath == "/api/pull");
        Assert.Equal(Model, request.Json().GetProperty("model").GetString());
        Assert.True(request.Json().GetProperty("stream").GetBoolean());
    }

    [Fact]
    public async Task Cancelling_pull_stops_local_wait_and_allows_an_independent_inspection()
    {
        using var blocked = new PausedStream("{\"status\":\"downloading\"}\n", "");
        bool finishedElsewhere = false;
        var server = Server(request => request.Uri.AbsolutePath switch
        {
            "/api/pull" => TestServer.Stream(blocked),
            "/api/tags" => TestServer.Json(finishedElsewhere ? Installed : Empty),
            "/api/ps" => TestServer.Json(Empty),
            "/api/show" => TestServer.Json(Show),
            _ => throw new InvalidOperationException()
        });
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target, Allow);
        await using var sameEngine = await context.CreateOllamaModelAdministratorAsync(Target, Allow);
        using var cancellation = new CancellationTokenSource();
        Task<OllamaMutationResult> pull = admin.PullAsync(cancellationToken: cancellation.Token);
        await blocked.Reading.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Error(sameEngine.PullAsync(), OdAiErrorKind.AdministrationBusy);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pull);
        Assert.True(blocked.CancellationObserved.Task.IsCompletedSuccessfully);
        Assert.Equal(OllamaModelPresence.Absent, (await admin.InspectAsync()).Observation.Installed);
        finishedElsewhere = true;
        Assert.Equal(OllamaModelPresence.Present, (await admin.InspectAsync()).Observation.Installed);
        Assert.Single(server.Requests, request => request.Uri.AbsolutePath == "/api/pull");
    }

    [Theory]
    [InlineData("{", OdAiErrorKind.InvalidResponse)]
    [InlineData("""{"status":"pulling"}""", OdAiErrorKind.IncompleteResponse)]
    [InlineData("""{"error":"private registry details"}""", OdAiErrorKind.ProviderFailure)]
    public async Task Failed_or_unacknowledged_pull_is_not_retried(string body, OdAiErrorKind kind)
    {
        var server = Server(request => request.Uri.AbsolutePath == "/api/pull" ? TestServer.Stream(body) : TestServer.Json(Empty));
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target, Allow);
        var error = await Error(admin.PullAsync(), kind);
        Assert.DoesNotContain("private registry details", error.Message);
        Assert.Single(server.Requests, r => r.Uri.AbsolutePath == "/api/pull");
    }

    [Fact]
    public async Task Acknowledgement_is_distinct_from_the_observed_runner_state()
    {
        int requests = 0;
        var server = Server(request => request.Uri.AbsolutePath switch
        {
            "/api/tags" => TestServer.Json(Installed),
            "/api/ps" => Interlocked.Increment(ref requests) == 2 ? TestServer.Json("", HttpStatusCode.NotImplemented) : TestServer.Json(Resident),
            "/api/show" => TestServer.Json(Show),
            "/api/generate" => TestServer.Json(Unloaded),
            _ => throw new InvalidOperationException()
        });
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target, Allow);
        var unobserved = await admin.UnloadAsync();
        Assert.Null(unobserved.DesiredStateObserved);
        Assert.Equal(OllamaModelPresence.Unknown, unobserved.Observation.Resident);
        var stillResident = await admin.UnloadAsync();
        Assert.False(stillResident.DesiredStateObserved);
        Assert.Equal(OllamaModelPresence.Present, stillResident.Observation.Resident);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, OdAiErrorKind.AdministrationBusy)]
    [InlineData(HttpStatusCode.Forbidden, OdAiErrorKind.AccessDenied)]
    public async Task Engine_refusals_and_overload_are_classified_without_retry(HttpStatusCode status, OdAiErrorKind kind)
    {
        var server = Server(request => request.Uri.AbsolutePath == "/api/pull"
            ? TestServer.Json("private engine details", status) : TestServer.Json(Empty));
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target, Allow);
        var error = await Error(admin.PullAsync(), kind);
        Assert.Equal(status, error.StatusCode);
        Assert.DoesNotContain("private engine details", error.Message);
        Assert.Single(server.Requests, request => request.Uri.AbsolutePath == "/api/pull");
    }

    [Fact]
    public async Task Invalid_destination_model_or_load_options_never_send_requests()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        await Error(context.CreateOllamaModelAdministratorAsync(Target with { Model = "implicit-tag" }), OdAiErrorKind.InvalidConfiguration);
        await Error(context.CreateOllamaModelAdministratorAsync(Target with { Model = "../x:latest" }), OdAiErrorKind.InvalidConfiguration);
        await Error(context.CreateOllamaModelAdministratorAsync(Target with { Endpoint = new("http://example.test/") }), OdAiErrorKind.InvalidConfiguration);
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target, Allow);
        await Error(admin.LoadAsync(new(0)), OdAiErrorKind.InvalidConfiguration);
        await Error(admin.LoadAsync(new(KeepAlive: TimeSpan.Zero)), OdAiErrorKind.InvalidConfiguration);
        await Error(admin.UnloadAsync("not-a-digest"), OdAiErrorKind.InvalidConfiguration);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData("hf.co/org/repo:Q4_K_M", "huggingface.co/org/repo:Q4_K_M")]
    [InlineData("huggingface.co/org/repo", "hf.co/org/repo:latest")]
    public async Task Installed_hugging_face_model_can_load_without_permitting_pull(string requested, string installed)
    {
        bool resident = false;
        string entry = $$"""{"models":[{"model":"{{installed}}","context_length":4096}]}""";
        var server = Server(request =>
        {
            if (request.Uri.AbsolutePath == "/api/generate")
            {
                Assert.Equal(requested, request.Json().GetProperty("model").GetString());
                resident = true;
                return TestServer.Json($$"""{"model":"{{installed}}","done":true,"done_reason":"load"}""");
            }
            return TestServer.Json(request.Uri.AbsolutePath switch
            {
                "/api/tags" => entry,
                "/api/ps" => resident ? entry : Empty,
                "/api/show" => Show,
                _ => throw new InvalidOperationException("Unexpected provider call.")
            });
        });
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target with { Model = requested }, Allow);
        await Error(admin.PullAsync(), OdAiErrorKind.CapabilityUnsupported);
        Assert.Empty(server.Requests);

        var result = await admin.LoadAsync(new(ContextLength: 4096));

        Assert.True(result.DesiredStateObserved);
        Assert.Single(server.Requests, request => request.Uri.AbsolutePath == "/api/generate");
    }

    [Theory]
    [InlineData(false, OdAiErrorKind.ModelNotFound)]
    [InlineData(true, OdAiErrorKind.CapabilityUnsupported)]
    public async Task Hugging_face_reference_never_loads_an_absent_or_remote_model(bool installed, OdAiErrorKind failure)
    {
        const string model = "hf.co/org/repo:latest";
        var server = Server(request => TestServer.Json(request.Uri.AbsolutePath switch
        {
            "/api/tags" when installed => """{"models":[{"model":"hf.co/org/repo:latest"}]}""",
            "/api/tags" or "/api/ps" => Empty,
            "/api/show" => """{"remote_host":"https://example.test","capabilities":["completion"]}""",
            _ => throw new InvalidOperationException("Unexpected provider call.")
        }));
        await using var context = await server.OpenAsync();
        await using var admin = await context.CreateOllamaModelAdministratorAsync(Target with { Model = model }, Allow);
        await Error(admin.LoadAsync(), failure);
        Assert.DoesNotContain(server.Requests, request => request.Uri.AbsolutePath is "/api/generate" or "/api/pull");
    }

    private static TestServer Server(Func<TestServer.ObservedRequest, HttpResponseMessage> respond) =>
        new() { Reply = (request, _) => Task.FromResult(respond(request)) };

    private static ValueTask<bool> Allow(OllamaMutationRequest _, CancellationToken __) => ValueTask.FromResult(true);

    private static async Task<OdAiException> Error(Task task, OdAiErrorKind kind)
    {
        var error = await Assert.ThrowsAsync<OdAiException>(() => task);
        Assert.Equal(kind, error.Kind);
        return error;
    }

    private sealed class InlineProgress : IProgress<OllamaPullProgress>
    {
        internal List<OllamaPullProgress> Updates { get; } = [];
        public void Report(OllamaPullProgress value) => Updates.Add(value);
    }
}
