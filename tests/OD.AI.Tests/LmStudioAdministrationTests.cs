using System.Net;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Qualifies the native v1 protocol and the separation from compatible chat.</summary>
public sealed class LmStudioAdministrationTests
{
    private static readonly Uri Native = new("https://fixture.example/native/api/v1/");
    private const string Model = "publisher/model";
    private const string LoadAcknowledgement = """{"status":"loaded","instance_id":"fixture-2","load_config":{"context_length":512,"offload_kv_cache_to_gpu":false}}""";
    private const string Idle = """
        {"models":[{"key":"publisher/model","type":"llm","format":"gguf","size_bytes":42,"max_context_length":4096,
        "loaded_instances":[{"id":"fixture-1","config":{"context_length":1024}}]}]}
        """;
    private const string Loaded = """
        {"models":[{"key":"publisher/model","type":"llm","format":"gguf","size_bytes":42,"max_context_length":4096,
        "loaded_instances":[{"id":"fixture-1","config":{"context_length":1024}},
        {"id":"fixture-2","engine":"llama.cpp","config":{"context_length":512,"eval_batch_size":64,"offload_kv_cache_to_gpu":false}}]}]}
        """;

    [Fact]
    public async Task Uses_exact_instance_and_independent_catalogue_observations()
    {
        bool loaded = false;
        var approvals = new List<LmStudioMutationRequest>();
        var server = new TestServer
        {
            Reply = (request, cancellationToken) =>
            {
                Assert.Equal(Native.Host, request.Uri.Host);
                Assert.StartsWith(Native.AbsolutePath, request.Uri.AbsolutePath);
                return Task.FromResult(request.Uri.Segments[^1] switch
                {
                    "models" => TestServer.Json(loaded ? Loaded : Idle),
                    "load" => Load(),
                    "unload" => Unload(),
                    _ => throw new InvalidOperationException("Unexpected route.")
                });

                HttpResponseMessage Load()
                {
                    Assert.False(loaded);
                    Assert.Equal(HttpMethod.Post, request.Method);
                    var json = request.Json();
                    Assert.Equal(Model, json.GetProperty("model").GetString());
                    Assert.Equal(512, json.GetProperty("context_length").GetInt32());
                    Assert.Equal(64, json.GetProperty("eval_batch_size").GetInt32());
                    Assert.False(json.GetProperty("offload_kv_cache_to_gpu").GetBoolean());
                    Assert.True(json.GetProperty("echo_load_config").GetBoolean());
                    Assert.False(json.TryGetProperty("gpu_offload", out _));
                    loaded = true;
                    return TestServer.Json(LoadAcknowledgement);
                }

                HttpResponseMessage Unload()
                {
                    Assert.True(loaded);
                    Assert.Equal(HttpMethod.Post, request.Method);
                    Assert.Equal("fixture-2", request.Json().GetProperty("instance_id").GetString());
                    loaded = false;
                    return TestServer.Json("""{"instance_id":"fixture-2"}""");
                }
            }
        };
        await using var context = await server.OpenAsync();
        await using var client = await context.CreateLmStudioModelAdministratorAsync(Native,
            (request, _) => { approvals.Add(request); return ValueTask.FromResult(true); });

        var settings = new LmStudioLoadOptions(512, 64, false);
        LmStudioResidenceResult load = await client.LoadAsync(Model, settings);
        Assert.True(load.DesiredStateObserved);
        Assert.Equal("fixture-2", load.InstanceId);
        Assert.Equal(new LmStudioLoadOptions(512, null, false), load.AppliedSettings);
        LmStudioInstalledModel observed = Assert.Single(load.Inventory!.Models);
        Assert.Equal(42, observed.SizeBytes);
        Assert.Equal(settings, observed.LoadedInstances[1].Settings);
        Assert.Equal(new Uri(Native, "models"), load.Inventory.Source);
        Assert.Equal(
            ["fixture-1"],
            (await client.UnloadAsync(load.InstanceId)).Inventory!.Models.Single().LoadedInstances.Select(instance => instance.Id));
        Assert.Equal(new LmStudioMutationRequest(LmStudioModelOperation.Load, Native, Model, settings), approvals[0]);
        Assert.Equal(new LmStudioMutationRequest(LmStudioModelOperation.Unload, Native, "fixture-2"), approvals[1]);
        Assert.Equal(new[] { "models", "load", "models", "models", "unload", "models" },
            server.Requests.Select(request => request.Uri.Segments[^1]));
    }

    [Fact]
    public async Task Download_reports_documented_states_and_rejects_an_unrelated_job()
    {
        const string source = "https://huggingface.co/example/model";
        var replies = new Queue<string>(
        [
            """{"status":"downloading","job_id":"job_1"}""",
            """{"status":"downloading","job_id":"job_1","downloaded_bytes":7,"total_size_bytes":42}""",
            """{"status":"paused","job_id":"job_1"}""",
            """{"status":"completed","job_id":"job_1","downloaded_bytes":42,"total_size_bytes":42}""",
            """{"status":"failed","job_id":"wrong_job"}""",
            """{"status":"already_downloaded"}"""
        ]);
        var server = new TestServer { Reply = (request, _) =>
        {
            if (request.Method == HttpMethod.Post)
            {
                Assert.Equal(new Uri(Native, "models/download"), request.Uri);
                Assert.Equal(source, request.Json().GetProperty("model").GetString());
                Assert.Equal("Q4_K_M", request.Json().GetProperty("quantization").GetString());
            }
            else
                Assert.Equal(new Uri(Native, "models/download/status/job_1"), request.Uri);
            return Task.FromResult(TestServer.Json(replies.Dequeue()));
        }};
        await using var context = await server.OpenAsync();
        await using var client = await context.CreateLmStudioModelAdministratorAsync(Native, (request, _) =>
            ValueTask.FromResult(request.Operation == LmStudioModelOperation.Download &&
                request.Identifier == source && request.Quantization == "Q4_K_M"));

        var start = await client.StartDownloadAsync(source, "Q4_K_M");
        Assert.Equal("job_1", start.JobId);
        Assert.Equal(LmStudioDownloadState.Downloading, start.State);
        var progress = await client.GetDownloadStatusAsync(start.JobId!);
        Assert.Equal(7, progress.DownloadedBytes);
        Assert.Equal(42, progress.TotalBytes);
        Assert.Equal(LmStudioDownloadState.Paused, (await client.GetDownloadStatusAsync(start.JobId!)).State);
        var completed = await client.GetDownloadStatusAsync(start.JobId!);
        Assert.Equal(LmStudioDownloadState.Completed, completed.State);
        Assert.Equal(42, completed.DownloadedBytes);
        var wrong = await Assert.ThrowsAsync<OdAiException>(() => client.GetDownloadStatusAsync(start.JobId!));
        Assert.Equal(OdAiErrorKind.ModelIdentityMismatch, wrong.Kind);
        var existing = await client.StartDownloadAsync(source, "Q4_K_M");
        Assert.Equal(LmStudioDownloadState.AlreadyDownloaded, existing.State);
        Assert.Null(existing.JobId);
    }

    [Fact]
    public async Task Native_routes_and_credentials_are_independent_of_compatible_chat()
    {
        var server = new TestServer { Reply = (request, _) => Task.FromResult(request.Uri.AbsolutePath switch
        {
            "/native/api/v1/models" => TestServer.Json("""{"error":{"message":"disabled"}}""", HttpStatusCode.Forbidden),
            "/v1/chat/completions" => TestServer.Json(OpenAiProviderTests.Full),
            _ => throw new InvalidOperationException("Unexpected fallback route.")
        }) };
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) => ValueTask.FromResult<OdAiCredential?>(
                new(OdAiCredentialKind.ApiKey, reference))
        });
        await using var client = await context.CreateLmStudioModelAdministratorAsync(Native, credentialReference: "fixture-admin");
        using var chat = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.OpenAiCompatible, Model)
        {
            Endpoint = new Uri(Native, "/v1/")
        });
        Assert.Equal(OdAiErrorKind.AccessDenied,
            (await Assert.ThrowsAsync<OdAiException>(() => client.GetInventoryAsync())).Kind);
        Assert.Equal("Hello", (await chat.GetResponseAsync(TestServer.Messages)).Text);
        Assert.Equal<string?>(["Bearer fixture-admin", null], server.Requests.Select(request => request.Authorization));
        await Assert.ThrowsAsync<OdAiException>(() => context.CreateLmStudioModelAdministratorAsync(new Uri(Native, "/v1/")));
        Assert.Equal(2, server.Requests.Count);
    }

    [Fact]
    public async Task Denies_mutations_and_invalid_parameters_before_network_access()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        await using var reader = await context.CreateLmStudioModelAdministratorAsync(Native);
        await using var denied = await context.CreateLmStudioModelAdministratorAsync(Native, (_, _) => ValueTask.FromResult(false));
        await using var writer = await context.CreateLmStudioModelAdministratorAsync(Native, (_, _) => ValueTask.FromResult(true));
        Assert.Equal(OdAiErrorKind.AccessDenied, (await Assert.ThrowsAsync<OdAiException>(() => reader.LoadAsync(Model))).Kind);
        Assert.Equal(OdAiErrorKind.AccessDenied, (await Assert.ThrowsAsync<OdAiException>(() => denied.UnloadAsync("fixture-2"))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => writer.LoadAsync(Model, new(ContextLength: 0)))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => writer.GetDownloadStatusAsync("../load"))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => writer.StartDownloadAsync("https://example.org/model"))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() =>
                writer.StartDownloadAsync("https://huggingface.co/example/model/blob/main/test.gguf"))).Kind);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task A_missing_native_route_never_tries_an_alternative()
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json("not found", HttpStatusCode.NotFound)) };
        await using var context = await server.OpenAsync();
        await using var client = await context.CreateLmStudioModelAdministratorAsync(Native);
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() => client.GetInventoryAsync())).Kind);
        Assert.Equal(new Uri(Native, "models"), Assert.Single(server.Requests).Uri);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, OdAiErrorKind.InvalidResponse)]
    [InlineData(HttpStatusCode.Forbidden, OdAiErrorKind.AccessDenied)]
    [InlineData(null, OdAiErrorKind.Transport)]
    public async Task An_unobservable_load_preserves_the_acknowledged_instance_id(
        HttpStatusCode? observationStatus, OdAiErrorKind expected)
    {
        int reads = 0;
        var server = new TestServer { Reply = (request, _) =>
        {
            if (request.Method == HttpMethod.Post)
                return Task.FromResult(TestServer.Json(LoadAcknowledgement));
            if (Interlocked.Increment(ref reads) == 1)
                return Task.FromResult(TestServer.Json(Idle));
            return observationStatus is { } status
                ? Task.FromResult(TestServer.Json("invalid json", status))
                : Task.FromException<HttpResponseMessage>(new HttpRequestException("Fixture observation disconnected."));
        }};
        await using var context = await server.OpenAsync();
        await using var client = await context.CreateLmStudioModelAdministratorAsync(Native, (_, _) => ValueTask.FromResult(true));
        LmStudioResidenceResult loaded = await client.LoadAsync(Model);
        Assert.Equal("fixture-2", loaded.InstanceId);
        Assert.Equal(new LmStudioLoadOptions(512, null, false), loaded.AppliedSettings);
        Assert.Null(loaded.DesiredStateObserved);
        Assert.Equal(expected, loaded.ObservationError);
        Assert.Single(server.Requests, request => request.Method == HttpMethod.Post);
        Assert.Equal(2, reads);
    }

    [Theory]
    [InlineData(false, OdAiErrorKind.InvalidConfiguration)]
    [InlineData(true, OdAiErrorKind.CapabilityUnsupported)]
    public async Task Model_specific_load_limits_are_checked_before_sending_a_mutation(bool mlx, OdAiErrorKind expected)
    {
        string inventory = mlx ? Idle.Replace("gguf", "mlx", StringComparison.Ordinal) : Idle;
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(inventory)) };
        await using var context = await server.OpenAsync();
        await using var client = await context.CreateLmStudioModelAdministratorAsync(Native, (_, _) => ValueTask.FromResult(true));
        var options = mlx ? new LmStudioLoadOptions(EvalBatchSize: 64) : new LmStudioLoadOptions(ContextLength: 4097);

        var error = await Assert.ThrowsAsync<OdAiException>(() => client.LoadAsync(Model, options));
        Assert.Equal(expected, error.Kind);
        Assert.Equal(HttpMethod.Get, Assert.Single(server.Requests).Method);
    }

    [Fact]
    public async Task Unload_never_substitutes_a_model_key_or_accepts_a_different_acknowledged_instance()
    {
        var server = new TestServer { Reply = (request, _) => Task.FromResult(request.Method == HttpMethod.Post
            ? TestServer.Json("""{"instance_id":"a-different-instance"}""")
            : TestServer.Json(Loaded)) };
        await using var context = await server.OpenAsync();
        await using var client = await context.CreateLmStudioModelAdministratorAsync(Native, (_, _) => ValueTask.FromResult(true));

        Assert.Equal(OdAiErrorKind.ModelNotFound,
            (await Assert.ThrowsAsync<OdAiException>(() => client.UnloadAsync(Model))).Kind);
        Assert.All(server.Requests, request => Assert.Equal(HttpMethod.Get, request.Method));
        Assert.Equal(OdAiErrorKind.ModelIdentityMismatch,
            (await Assert.ThrowsAsync<OdAiException>(() => client.UnloadAsync("fixture-2"))).Kind);
        Assert.Equal("fixture-2", Assert.Single(server.Requests, request => request.Method == HttpMethod.Post)
            .Json().GetProperty("instance_id").GetString());
    }

    [Fact]
    public async Task Serializes_local_writes_and_keeps_inventory_reads_available()
    {
        var entering = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(Idle)) };
        await using var context = await server.OpenAsync();
        await using var first = await context.CreateLmStudioModelAdministratorAsync(Native, async (_, token) =>
        {
            entering.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return true;
        });
        await using var second = await context.CreateLmStudioModelAdministratorAsync(Native, (_, _) => ValueTask.FromResult(true));
        using var cancellation = new CancellationTokenSource();
        Task<LmStudioResidenceResult> waiting = first.LoadAsync(Model, cancellationToken: cancellation.Token);
        await entering.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(OdAiErrorKind.AdministrationBusy,
            (await Assert.ThrowsAsync<OdAiException>(() => second.UnloadAsync("fixture-1"))).Kind);
        Assert.Single((await second.GetInventoryAsync()).Models);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        Assert.Equal(OdAiErrorKind.ModelNotFound,
            (await Assert.ThrowsAsync<OdAiException>(() => second.UnloadAsync("not-resident"))).Kind);
        Assert.All(server.Requests, request => Assert.Equal(HttpMethod.Get, request.Method));
    }

    [Fact]
    public async Task A_cancelled_read_leaves_the_download_queryable_without_starting_another_job()
    {
        var reading = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int polls = 0;
        var server = new TestServer { Reply = async (request, token) =>
        {
            if (request.Method == HttpMethod.Post)
                return TestServer.Json("""{"status":"downloading","job_id":"job_1"}""");
            if (Interlocked.Increment(ref polls) == 1)
            {
                reading.SetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
            }
            return TestServer.Json("""{"status":"completed","job_id":"job_1"}""");
        }};
        await using var context = await server.OpenAsync();
        await using var client = await context.CreateLmStudioModelAdministratorAsync(Native, (_, _) => ValueTask.FromResult(true));
        var download = await client.StartDownloadAsync("publisher/test");
        using var cancellation = new CancellationTokenSource();
        var pending = client.GetDownloadStatusAsync(download.JobId!, cancellation.Token);
        await reading.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.Equal(LmStudioDownloadState.Completed, (await client.GetDownloadStatusAsync(download.JobId!)).State);
        Assert.Single(server.Requests, request => request.Method == HttpMethod.Post);
    }
}
