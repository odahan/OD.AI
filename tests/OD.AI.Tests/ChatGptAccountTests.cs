using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Qualifies the extracted account sequence using a protected-store double and synthetic OpenAI replies.</summary>
public sealed class ChatGptAccountTests
{
    private const string Reference = "fixture-account";
    private const string Catalogue = """{"models":[{"slug":"hidden","visibility":"hidden"},{"slug":"fixture","display_name":"Fixture Model","visibility":"list"}]}""";
    private const string Delta = """{"type":"response.output_text.delta","delta":"Hello"}""";
    private const string Completed = """{"type":"response.completed","response":{"id":"fixture-response","status":"completed","output":[{"content":[{"type":"output_text","text":"Hello"}]}],"usage":{"input_tokens":8,"output_tokens":2,"total_tokens":10}}}""";
    private static readonly ChatTarget Target = new(ChatProvider.ChatGptAccount, "fixture")
    {
        Authentication = ChatAuthentication.AccountSession,
        CredentialReference = Reference
    };

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Disabled_provider_refuses_before_browser_network_and_account_vault(bool openSource, bool registered)
    {
        var server = new TestServer();
        var vault = new Vault();
        var options = new OdAiOptions
        {
            IsAppOpenSource = openSource,
            ChatGptAccount = registered ? new("Fixture app", vault)
            {
                OpenBrowserAsync = (_, _) => throw new InvalidOperationException("Unexpected browser launch.")
            } : null,
            ProfileStore = new ImportedProfileStore(Target)
        };

        await using OdAiContext context = await server.OpenAsync(options);
        Assert.False(context.IsChatGptAccountEnabled);
        Assert.Equal(Target, (await context.LoadProfileAsync("imported")).Target);
        foreach (Func<Task> call in new Func<Task>[]
        {
            () => context.SignInWithChatGptAsync(Reference), () => context.SignOutOfChatGptAsync(Reference),
            () => context.GetChatGptAccountStatusAsync(Reference), () => context.ValidateTargetAsync(Target),
            () => context.CreateChatClientAsync(Target), () => context.CreateChatClientFromStoreAsync("imported"),
            () => context.GetModelCatalogueAsync(Target), () => context.TestConnectionAsync(Target),
            () => context.GetChatCapabilitiesAsync(Target), () => OdAi.CreateChatClientAsync(Target)
        })
        {
            var error = await Assert.ThrowsAsync<OdAiException>(call);
            Assert.Equal(OdAiErrorKind.ProviderDisabled, error.Kind);
        }

        Assert.Empty(server.Requests);
        Assert.Equal(0, vault.Accesses);
        using IChatClient ollama = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "test"));
        Assert.Equal("Hello", (await ollama.GetResponseAsync(TestServer.Messages)).Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Catalogue_and_both_chat_entry_points_use_only_the_selected_account_and_terminal_result(string trailingSpace)
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        string terminal = Completed.Replace("\"text\":\"Hello\"", $"\"text\":\"Hello{trailingSpace}\"", StringComparison.Ordinal);
        var server = new TestServer { Reply = (request, _) => Task.FromResult(request.Method == HttpMethod.Get
            ? TestServer.Json(Catalogue) : EventStream(Delta, terminal)) };
        await using OdAiContext context = await server.OpenAsync(Options(vault));
        Assert.True(context.IsChatGptAccountEnabled);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        Assert.Equal(0, vault.Accesses);
        ModelCatalogue list = await context.GetModelCatalogueAsync(Target);
        Assert.Equal("fixture", Assert.Single(list.Models));
        Assert.Equal("Fixture Model", list.DisplayNames!["fixture"]);
        var messages = new ChatMessage[] { new(ChatRole.System, "Be short."), new(ChatRole.User, "Synthetic input.") };
        Assert.Equal("Hello" + trailingSpace, (await client.GetResponseAsync(messages)).Text);
        Assert.Equal("Hello", (await client.GetStreamingResponseAsync(messages).ToChatResponseAsync()).Text);
        ChatSessionSnapshot statistics = client.GetService<ChatSessionStatistics>()!.GetSnapshot();
        Assert.Equal(2, statistics.CompletedCalls);
        Assert.Equal(new ChatTokenStatistics(16m, 2), statistics.InputTokens);
        Assert.Equal(new ChatTokenStatistics(4m, 2), statistics.OutputTokens);
        Assert.Equal(new ChatTokenStatistics(20m, 2), statistics.TotalTokens);
        Assert.Equal(3, server.Requests.Count);
        Assert.Single(server.Requests, request => request.Method == HttpMethod.Get);
        Assert.All(server.Requests, request =>
        {
            Assert.Equal("api.openai.com", request.Uri.Host);
            Assert.Equal("Bearer synthetic-access", request.Authorization);
            if (request.Method == HttpMethod.Get)
            {
                Assert.Equal("/v1/models", request.Uri.AbsolutePath);
                return;
            }
            Assert.Equal("/v1/responses", request.Uri.AbsolutePath);
            var body = request.Json();
            Assert.Equal("fixture", body.GetProperty("model").GetString());
            Assert.False(body.GetProperty("store").GetBoolean());
            Assert.True(body.GetProperty("stream").GetBoolean());
            Assert.Equal("Be short.", body.GetProperty("instructions").GetString());
            Assert.Equal("user", body.GetProperty("input")[0].GetProperty("role").GetString());
        });
    }

    [Fact]
    public async Task Concurrent_clients_share_a_cold_catalogue_and_explicit_discovery_refreshes_it()
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        var catalogueStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCatalogue = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var server = new TestServer
        {
            Reply = async (request, token) =>
            {
                if (request.Method == HttpMethod.Post)
                    return EventStream(Delta, Completed);

                catalogueStarted.TrySetResult();
                await releaseCatalogue.Task.WaitAsync(token);
                return TestServer.Json(Catalogue);
            }
        };
        await using OdAiContext context = await server.OpenAsync(Options(vault));
        using IChatClient first = await context.CreateChatClientAsync(Target);
        using IChatClient second = await context.CreateChatClientAsync(Target);
        Task<ChatResponse> one = first.GetResponseAsync(TestServer.Messages, cancellationToken: deadline.Token);
        await catalogueStarted.Task.WaitAsync(deadline.Token);
        Task<ChatResponse> two = second.GetResponseAsync(TestServer.Messages, cancellationToken: deadline.Token);
        releaseCatalogue.SetResult();

        Assert.All(await Task.WhenAll(one, two), response => Assert.Equal("Hello", response.Text));
        Assert.Single(server.Requests, request => request.Method == HttpMethod.Get);

        server.Reply = (_, _) => Task.FromResult(TestServer.Json("""{"models":[]}"""));
        Assert.Empty((await context.GetModelCatalogueAsync(Target, deadline.Token)).Models);
        var error = await Assert.ThrowsAsync<OdAiException>(() => first.GetResponseAsync(TestServer.Messages));
        Assert.Equal(OdAiErrorKind.ModelNotFound, error.Kind);
        Assert.Equal(2, server.Requests.Count(request => request.Method == HttpMethod.Get));
        Assert.Equal(2, server.Requests.Count(request => request.Method == HttpMethod.Post));
    }

    [Fact]
    public async Task Registrations_and_rotated_tokens_do_not_reuse_an_old_catalogue()
    {
        const string otherReference = "other-fixture-account";
        const string application = "Fixture app";
        var vault = new Vault();
        vault.Seed(application, Reference);
        vault.Seed(application, otherReference);
        string currentCatalogue = Catalogue;
        var server = new TestServer { Reply = (request, _) => Task.FromResult(request.Method == HttpMethod.Get
            ? TestServer.Json(currentCatalogue) : EventStream(Delta, Completed)) };
        await using OdAiContext context = await server.OpenAsync(Options(vault));
        using IChatClient first = await context.CreateChatClientAsync(Target);
        using IChatClient second = await context.CreateChatClientAsync(Target with { CredentialReference = otherReference });
        Assert.Equal("Hello", (await first.GetResponseAsync(TestServer.Messages)).Text);

        currentCatalogue = """{"models":[]}""";
        var unavailable = await Assert.ThrowsAsync<OdAiException>(() => second.GetResponseAsync(TestServer.Messages));
        Assert.Equal(OdAiErrorKind.ModelNotFound, unavailable.Kind);
        Assert.Equal("Hello", (await first.GetResponseAsync(TestServer.Messages)).Text);

        JsonObject rotated = JsonNode.Parse(vault.Read(application, Reference)!)!.AsObject();
        rotated["access_token"] = "synthetic-new-token";
        vault.Write(application, Reference, rotated.ToJsonString());

        var removed = await Assert.ThrowsAsync<OdAiException>(() => first.GetResponseAsync(TestServer.Messages));
        Assert.Equal(OdAiErrorKind.ModelNotFound, removed.Kind);
        Assert.Equal(3, server.Requests.Count(request => request.Method == HttpMethod.Get));
        Assert.Equal(2, server.Requests.Count(request => request.Method == HttpMethod.Post));
        Assert.Equal("Bearer synthetic-new-token", server.Requests.Last().Authorization);
    }

    [Fact]
    public async Task Disabled_account_targets_still_report_unsupported_capabilities()
    {
        var server = new TestServer();
        await using OdAiContext context = await server.OpenAsync(new OdAiOptions { ProfileStore = new ImportedProfileStore(Target) });
        var embeddings = new EmbeddingTarget(Target.Provider, Target.Model)
        {
            Authentication = Target.Authentication,
            CredentialReference = Target.CredentialReference
        };
        CapabilityAssessment[] capabilities = await Task.WhenAll(
            context.GetSpeechCapabilityAsync(Target), context.GetDecisionCapabilityAsync(Target),
            context.GetRerankCapabilityAsync(Target), context.GetImageGenerationCapabilityAsync(Target),
            context.GetEmbeddingCapabilityAsync(embeddings));
        Assert.All(capabilities, item => Assert.Equal(CapabilityStatus.Unsupported, item.Status));

        foreach (Func<Task> acquire in new Func<Task>[]
        {
            () => context.CreateSpeechTranscriberFromStoreAsync("imported"),
            () => context.CreateSpeechSynthesizerFromStoreAsync("imported"),
            () => context.CreateDecisionClientFromStoreAsync("imported"),
            () => context.CreateRerankClientFromStoreAsync("imported"),
            () => context.CreateImageGenerationClientFromStoreAsync("imported"),
            () => context.CreateEmbeddingGeneratorAsync(embeddings)
        })
        {
            var error = await Assert.ThrowsAsync<OdAiException>(acquire);
            Assert.Equal(OdAiErrorKind.CapabilityUnsupported, error.Kind);
        }

        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Loopback_rejects_malformed_callback_and_accepts_the_next_request()
    {
        using var callback = new ChatGptLoopbackCallback();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var redirect = new Uri(callback.RedirectUri);
        Task<Uri> pending = callback.ReceiveAsync(deadline.Token);

        using (var connection = new TcpClient())
        {
            await connection.ConnectAsync(redirect.Host, redirect.Port, deadline.Token);
            using NetworkStream stream = connection.GetStream();
            await stream.WriteAsync(Encoding.ASCII.GetBytes(
                $"GET {redirect.AbsolutePath}?state=%zz HTTP/1.1\r\nHost: {redirect.Authority}\r\n\r\n"), deadline.Token);
            using var reader = new StreamReader(stream);
            Assert.StartsWith("HTTP/1.1 400 ", await reader.ReadLineAsync(deadline.Token));
        }

        using var browser = new HttpClient(new HttpClientHandler { UseProxy = false });
        using var response = await browser.GetAsync(callback.RedirectUri + "?state=fixture", deadline.Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("?state=fixture", (await pending).Query);
    }

    [Fact]
    public async Task Other_application_and_connection_cannot_use_the_registration_and_options_fail_before_network()
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        vault.Seed("Fixture app", "without-consent", scope: "openid");
        var server = new TestServer();
        await using OdAiContext local = await server.OpenAsync(Options(vault));
        await using OdAiContext other = await server.OpenAsync(Options(vault, "Other app"));
        Assert.Equal(ChatGptAccountStatus.Authorized, await local.GetChatGptAccountStatusAsync(Reference));
        Assert.Equal(ChatGptAccountStatus.PermissionRequired, await local.GetChatGptAccountStatusAsync("without-consent"));
        Assert.Equal(ChatGptAccountStatus.Disconnected, await other.GetChatGptAccountStatusAsync(Reference));

        await Assert.ThrowsAsync<OdAiException>(() => other.GetModelCatalogueAsync(Target));
        await Assert.ThrowsAsync<OdAiException>(() => local.GetModelCatalogueAsync(Target with { CredentialReference = "without-consent" }));
        await Assert.ThrowsAsync<OdAiException>(() => local.CreateChatClientAsync(Target with { Endpoint = new("https://different.example/v1/") }));
        using IChatClient client = await local.CreateChatClientAsync(Target);
        var unsupported = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages, new() { Temperature = 0.2f }));
        Assert.Equal(OdAiErrorKind.InvalidConfiguration, unsupported.Kind);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData("[DONE]", OdAiErrorKind.IncompleteResponse)]
    [InlineData("{\"type\":\"response.incomplete\"}", OdAiErrorKind.IncompleteResponse)]
    [InlineData("{\"type\":\"response.refusal.done\",\"refusal\":\"synthetic-sensitive\"}", OdAiErrorKind.ProviderFailure)]
    [InlineData("{\"type\":\"response.failed\",\"response\":{\"error\":{\"code\":\"subscription_sharing_usage_limit_exceeded\"}}}", OdAiErrorKind.QuotaExceeded)]
    public async Task Partial_refused_and_failed_responses_do_not_succeed_or_retry(string terminal, OdAiErrorKind kind)
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        var server = new TestServer { Reply = (request, _) => Task.FromResult(request.Method == HttpMethod.Get
            ? TestServer.Json(Catalogue) : EventStream(Delta, terminal)) };
        await using OdAiContext context = await server.OpenAsync(Options(vault));
        using IChatClient client = await context.CreateChatClientAsync(Target);
        var error = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages));
        Assert.Equal(kind, error.Kind);
        Assert.DoesNotContain("synthetic-sensitive", error.ToString());
        Assert.Equal(2, server.Requests.Count);
    }

    [Fact]
    public async Task Inference_refusal_after_listing_has_no_fallback_and_hidden_models_are_not_sent()
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        var server = new TestServer { Reply = (request, _) => Task.FromResult(request.Method == HttpMethod.Get
            ? TestServer.Json(Catalogue) : TestServer.Json("""{"detail":"private refusal"}""", HttpStatusCode.Forbidden)) };
        await using OdAiContext context = await server.OpenAsync(Options(vault));
        using IChatClient hidden = await context.CreateChatClientAsync(Target with { Model = "hidden" });
        Assert.Equal(OdAiErrorKind.ModelNotFound,
            (await Assert.ThrowsAsync<OdAiException>(() => hidden.GetResponseAsync(TestServer.Messages))).Kind);
        Assert.Single(server.Requests);

        using IChatClient visible = await context.CreateChatClientAsync(Target);
        var refused = await Assert.ThrowsAsync<OdAiException>(() => visible.GetResponseAsync(TestServer.Messages));
        Assert.Equal(OdAiErrorKind.AccessDenied, refused.Kind);
        Assert.DoesNotContain("private refusal", refused.ToString());
        Assert.Single(server.Requests, request => request.Method == HttpMethod.Post);
        Assert.Equal(ChatGptAccountStatus.Disconnected, await context.GetChatGptAccountStatusAsync(Reference));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, true)]
    [InlineData(HttpStatusCode.Forbidden, true)]
    [InlineData(HttpStatusCode.Unauthorized, false)]
    public async Task Rejection_clears_only_the_selected_credentials_and_requires_sign_in(HttpStatusCode status, bool catalogue)
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        JsonObject record = JsonNode.Parse(vault.Read("Fixture app", Reference)!)!.AsObject();
        record["id_token"] = "synthetic-id";
        vault.Write("Fixture app", Reference, record.ToJsonString());
        vault.Seed("Fixture app", "other-registration");
        vault.Seed("Other app", Reference);
        var server = new TestServer { Reply = (request, _) => Task.FromResult(!catalogue && request.Method == HttpMethod.Get
            ? TestServer.Json(Catalogue) : TestServer.Json("""{"detail":"private refusal"}""", status)) };
        await using OdAiContext context = await server.OpenAsync(Options(vault));
        using IChatClient client = await context.CreateChatClientAsync(Target);
        var error = await Assert.ThrowsAsync<OdAiException>(async () =>
        {
            if (catalogue)
                await context.GetModelCatalogueAsync(Target);
            else
                await client.GetResponseAsync(TestServer.Messages);
        });

        Assert.Equal(OdAiErrorKind.AccessDenied, error.Kind);
        Assert.Equal(status, error.StatusCode);
        Assert.DoesNotContain("private refusal", error.ToString());
        Assert.Equal(ChatGptAccountStatus.Disconnected, await context.GetChatGptAccountStatusAsync(Reference));
        Assert.Equal(ChatGptAccountStatus.Authorized, await context.GetChatGptAccountStatusAsync("other-registration"));
        Assert.NotNull(vault.Read("Other app", Reference));
        JsonObject saved = JsonNode.Parse(vault.Read("Fixture app", Reference)!)!.AsObject();
        Assert.Equal("issued-fixture", (string?)saved["client_id"]);
        Assert.Equal("fixture-subject", (string?)saved["subject"]);
        Assert.All(new[] { "access_token", "refresh_token", "id_token", "scope", "expires_at" },
            field => Assert.False(saved.ContainsKey(field)));
        var followUp = await Assert.ThrowsAsync<OdAiException>(() => context.GetModelCatalogueAsync(Target));
        Assert.Equal(OdAiErrorKind.CredentialUnavailable, followUp.Kind);
        Assert.Equal(catalogue ? 1 : 2, server.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "subscription_sharing_user_not_eligible", OdAiErrorKind.AccessDenied)]
    [InlineData(HttpStatusCode.Forbidden, "subscription_sharing_route_not_supported", OdAiErrorKind.AccessDenied)]
    [InlineData(HttpStatusCode.TooManyRequests, "subscription_sharing_usage_limit_exceeded", OdAiErrorKind.QuotaExceeded)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "subscription_sharing_usage_unavailable", OdAiErrorKind.ProviderFailure)]
    public async Task Policy_quota_and_temporary_failures_preserve_the_session(HttpStatusCode status, string code, OdAiErrorKind kind)
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        string? previous = vault.Read("Fixture app", Reference);
        var body = new JsonObject { ["error"] = new JsonObject { ["code"] = code } };
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(body.ToJsonString(), status)) };
        await using OdAiContext context = await server.OpenAsync(Options(vault));

        var error = await Assert.ThrowsAsync<OdAiException>(() => context.GetModelCatalogueAsync(Target));

        Assert.Equal(kind, error.Kind);
        Assert.Equal(status, error.StatusCode);
        Assert.Equal(ChatGptAccountStatus.Authorized, await context.GetChatGptAccountStatusAsync(Reference));
        Assert.Equal(previous, vault.Read("Fixture app", Reference));
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Late_rejection_cannot_clear_a_credential_rotated_by_another_context()
    {
        var vault = new Vault();
        var otherVault = new Vault(vault.Storage);
        vault.Seed("Fixture app", Reference);
        var oldRequestSent = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseRejection = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var refreshStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseRefresh = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var server = new TestServer { Reply = async (request, token) =>
        {
            if (request.Uri.Host == "auth.openai.com")
            {
                refreshStarted.TrySetResult();
                await releaseRefresh.Task.WaitAsync(token);
                return TestServer.Json("""{"access_token":"synthetic-rotated","refresh_token":"synthetic-refresh-2","token_type":"Bearer","expires_in":3600}""");
            }
            if (request.Authorization == "Bearer synthetic-access")
            {
                oldRequestSent.TrySetResult();
                await releaseRejection.Task.WaitAsync(token);
                return TestServer.Json("{}", HttpStatusCode.Unauthorized);
            }
            Assert.Equal("Bearer synthetic-rotated", request.Authorization);
            return TestServer.Json(Catalogue);
        } };
        await using OdAiContext original = await server.OpenAsync(Options(vault));
        await using OdAiContext concurrent = await server.OpenAsync(Options(otherVault));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        Task<OdAiException> rejected = Assert.ThrowsAsync<OdAiException>(() => original.GetModelCatalogueAsync(Target, deadline.Token));
        await oldRequestSent.Task.WaitAsync(deadline.Token);

        await using (await otherVault.AcquireLeaseAsync("Fixture app", Reference, deadline.Token))
            otherVault.Seed("Fixture app", Reference, expiry: 1);
        Task<ModelCatalogue> renewed = concurrent.GetModelCatalogueAsync(Target, deadline.Token);
        await refreshStarted.Task.WaitAsync(deadline.Token);
        try
        {
            releaseRejection.TrySetResult();
            await vault.LeaseContended.Task.WaitAsync(deadline.Token);
        }
        finally
        {
            releaseRefresh.TrySetResult();
        }

        OdAiException error = await rejected;
        Assert.Equal(OdAiErrorKind.AccessDenied, error.Kind);
        Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
        Assert.Equal(new[] { "fixture" }, (await renewed).Models);
        Assert.Equal(ChatGptAccountStatus.Authorized, await original.GetChatGptAccountStatusAsync(Reference, deadline.Token));
        JsonObject saved = JsonNode.Parse(vault.Read("Fixture app", Reference)!)!.AsObject();
        Assert.Equal("synthetic-rotated", (string?)saved["access_token"]);
        Assert.Equal("synthetic-refresh-2", (string?)saved["refresh_token"]);
        Assert.Equal(3, server.Requests.Count);
    }

    [Fact]
    public async Task Concurrent_refresh_reuses_the_rotated_credential_across_vault_instances()
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference, expiry: 1);
        var refreshStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowRefresh = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var otherVault = new Vault(vault.Storage);
        var server = new TestServer { Reply = async (request, token) =>
        {
            if (request.Uri.Host != "auth.openai.com")
                return TestServer.Json(Catalogue);

            refreshStarted.TrySetResult();
            await allowRefresh.Task.WaitAsync(token);
            return TestServer.Json("""{"access_token":"synthetic-rotated","refresh_token":"synthetic-refresh-2","token_type":"Bearer","expires_in":3600}""");
        } };
        await using OdAiContext first = await server.OpenAsync(Options(vault));
        await using OdAiContext second = await server.OpenAsync(Options(otherVault));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        Task<ModelCatalogue> firstCatalogue = first.GetModelCatalogueAsync(Target, deadline.Token);
        await refreshStarted.Task.WaitAsync(deadline.Token);
        Task<ModelCatalogue> secondCatalogue = second.GetModelCatalogueAsync(Target, deadline.Token);
        try
        {
            await otherVault.LeaseContended.Task.WaitAsync(deadline.Token);
            Assert.Single(server.Requests);
        }
        finally
        {
            allowRefresh.TrySetResult();
        }
        await Task.WhenAll(firstCatalogue, secondCatalogue);
        var exchange = Assert.Single(server.Requests, request => request.Uri.Host == "auth.openai.com");
        Assert.Contains("refresh_token=synthetic-refresh", exchange.Body);
        Assert.All(server.Requests.Where(request => request.Uri.Host == "api.openai.com"),
            request => Assert.Equal("Bearer synthetic-rotated", request.Authorization));
        Assert.Equal("synthetic-refresh-2", (string?)JsonNode.Parse(vault.Read("Fixture app", Reference)!)!["refresh_token"]);
    }

    [Fact]
    public async Task Failed_read_back_restores_the_previous_protected_snapshot_without_releasing_the_new_token()
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference, expiry: 1);
        string? previous = vault.Read("Fixture app", Reference);
        vault.HideRotatedRecord = true;
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(
            """{"access_token":"synthetic-rotated","refresh_token":"synthetic-refresh-2","token_type":"Bearer","expires_in":3600}""")) };
        await using OdAiContext context = await server.OpenAsync(Options(vault));
        var error = await Assert.ThrowsAsync<OdAiException>(() => context.GetModelCatalogueAsync(Target));
        Assert.Equal(OdAiErrorKind.CredentialUnavailable, error.Kind);
        Assert.Equal(previous, vault.Read("Fixture app", Reference));
        Assert.Equal("auth.openai.com", Assert.Single(server.Requests).Uri.Host);
    }

    [Fact]
    public async Task Disabled_context_preserves_account_and_existing_provider_profiles_in_the_same_file()
    {
        string path = Path.Combine(Path.GetTempPath(), $"odai-profiles-{Guid.NewGuid():N}.json");
        try
        {
            var store = new JsonChatProfileStore(path);
            await store.SaveAsync("account", Target, expectedRevision: null);
            await using OdAiContext context = await OdAi.OpenAsync(new OdAiOptions { ProfileStore = store });
            await context.SaveProfileAsync("local", new ChatTarget(ChatProvider.Ollama, "fixture-local"));
            Assert.Equal(Target, (await context.LoadProfileAsync("account")).Target);
            Assert.Equal("fixture-local", (await context.LoadProfileAsync("local")).Target.Model);
            Assert.Equal(OdAiErrorKind.ProviderDisabled,
                (await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientFromStoreAsync("account"))).Kind);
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
    public async Task Terminal_refresh_failure_clears_locally_usable_tokens_but_transient_failure_preserves_them(bool terminal)
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference, expiry: 1);
        var server = new TestServer { Reply = (_, _) => Task.FromResult(terminal
            ? TestServer.Json("""{"error":"invalid_grant"}""", HttpStatusCode.BadRequest)
            : TestServer.Json("""{"error":"temporarily_unavailable"}""", HttpStatusCode.ServiceUnavailable)) };
        await using OdAiContext context = await server.OpenAsync(Options(vault));
        await Assert.ThrowsAsync<OdAiException>(() => context.GetModelCatalogueAsync(Target));
        Assert.Single(server.Requests);
        Assert.Equal(terminal ? ChatGptAccountStatus.Disconnected : ChatGptAccountStatus.Authorized,
            await context.GetChatGptAccountStatusAsync(Reference));
    }

    [Fact]
    public async Task Sign_out_clears_only_the_selected_session_even_when_remote_revocation_fails()
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        vault.Seed("Fixture app", "other-registration");
        var server = new TestServer { Reply = (request, _) => Task.FromResult(request.Method == HttpMethod.Get
            ? TestServer.Json("""{"revocation_endpoint":"https://auth.openai.com/fixture/revoke"}""")
            : TestServer.Json("{}", HttpStatusCode.ServiceUnavailable)) };
        await using OdAiContext context = await server.OpenAsync(Options(vault));
        Assert.False(await context.SignOutOfChatGptAsync(Reference));
        Assert.Equal(ChatGptAccountStatus.Disconnected, await context.GetChatGptAccountStatusAsync(Reference));
        Assert.Equal(ChatGptAccountStatus.Authorized, await context.GetChatGptAccountStatusAsync("other-registration"));
        Assert.Equal(2, server.Requests.Count);
    }

    [Theory]
    [InlineData("""{"revocation_endpoint":"https://other.invalid/revoke"}""")]
    [InlineData("""{"revocation_endpoint":"https://auth.openai.com/revoke?unexpected=1"}""")]
    [InlineData("invalid metadata")]
    [InlineData(null)]
    public async Task Sign_out_clears_local_session_without_posting_to_unusable_revocation_endpoint(string? metadata)
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        var server = new TestServer
        {
            Reply = (_, _) => metadata is null
                ? Task.FromException<HttpResponseMessage>(new HttpRequestException("Fixture connection closed."))
                : Task.FromResult(TestServer.Json(metadata))
        };
        await using OdAiContext context = await server.OpenAsync(Options(vault));

        Assert.False(await context.SignOutOfChatGptAsync(Reference));
        Assert.Equal(ChatGptAccountStatus.Disconnected, await context.GetChatGptAccountStatusAsync(Reference));
        var request = Assert.Single(server.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/.well-known/openid-configuration", request.Uri.AbsolutePath);
        Assert.Null(request.Body);
    }

    [Theory]
    [InlineData("wrong", "fixture-subject")]
    [InlineData("matching", "other-subject")]
    public async Task Failed_reauthorization_preserves_the_prior_record(string callbackState, string subject)
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        string? previous = vault.Read("Fixture app", Reference);
        using var key = RSA.Create(2048);
        string? nonce = null;
        string? challenge = null;
        using var browser = new HttpClient(new HttpClientHandler { UseProxy = false });
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(request.Method == HttpMethod.Post
                ? Tokens(key, nonce!, subject, request.Body!, challenge!) : Keys(key))
        };
        var options = Options(vault, openBrowser: async (uri, token) =>
        {
            Dictionary<string, string> query = Query(uri.Query);
            nonce = query["nonce"];
            challenge = query["code_challenge"];
            string state = callbackState == "matching" ? query["state"] : "unexpected-state";
            using HttpResponseMessage response = await browser.GetAsync(query["redirect_uri"] + "?code=synthetic-code&state=" + state, token);
            response.EnsureSuccessStatusCode();
        });
        await using OdAiContext context = await server.OpenAsync(options);
        var error = await Assert.ThrowsAsync<OdAiException>(() => context.SignInWithChatGptAsync(Reference));
        Assert.Equal(OdAiErrorKind.AccessDenied, error.Kind);
        Assert.DoesNotContain("synthetic-code", error.ToString());
        Assert.Equal(previous, vault.Read("Fixture app", Reference));
        Assert.Equal(callbackState == "matching" ? 2 : 0, server.Requests.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task First_registration_uses_issued_client_id_and_signed_nonce_and_preserves_denied_consent(bool globalLease)
    {
        var vault = new Vault(globalLease: globalLease);
        using var key = RSA.Create(2048);
        string? nonce = null;
        string? challenge = null;
        using var browser = new HttpClient(new HttpClientHandler { UseProxy = false });
        var server = new TestServer { Reply = (request, _) => Task.FromResult(request.Method == HttpMethod.Post
            ? Tokens(key, nonce!, "fixture-subject", request.Body!, challenge!, "openid") : Keys(key)) };
        var options = Options(vault, openBrowser: async (uri, token) =>
        {
            Dictionary<string, string> query = Query(uri.Query);
            Assert.Equal("dynamic_agent_client", query["client_id"]);
            Assert.Equal("Fixture app", query["agent_name_hint"]);
            Assert.StartsWith("urn:uuid:", query["ext_agent_host_id"]);
            nonce = query["nonce"];
            challenge = query["code_challenge"];
            using HttpResponseMessage response = await browser.GetAsync(query["redirect_uri"] +
                "?code=synthetic-code&client_id=issued-fixture&state=" + query["state"], token);
            response.EnsureSuccessStatusCode();
        });
        await using OdAiContext context = await server.OpenAsync(options);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        Assert.Equal(ChatGptAccountStatus.PermissionRequired, await context.SignInWithChatGptAsync(Reference, deadline.Token));
        Assert.Equal(ChatGptAccountStatus.PermissionRequired, await context.GetChatGptAccountStatusAsync(Reference));
        await Assert.ThrowsAsync<OdAiException>(() => context.GetModelCatalogueAsync(Target));
        Assert.Equal(2, server.Requests.Count);
    }

    [Fact]
    public async Task Authorized_registration_runs_through_refresh_inference_and_sign_out()
    {
        var vault = new Vault();
        var events = new ConcurrentQueue<OdAiEvent>();
        using var key = RSA.Create(2048);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        CancellationToken token = deadline.Token;
        using var browser = new HttpClient(new HttpClientHandler { UseProxy = false });
        string? nonce = null;
        string? challenge = null;
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(request.Uri.AbsolutePath switch
            {
                "/api/accounts/oauth/token" => Query(request.Body!)["grant_type"] == "authorization_code"
                    ? Tokens(key, nonce!, "fixture-subject", request.Body!, challenge!, expiresIn: 1, refresh: "fixture-initial-refresh")
                    : Refresh(request),
                "/.well-known/jwks.json" => Keys(key),
                "/.well-known/openid-configuration" => TestServer.Json("""{"revocation_endpoint":"https://auth.openai.com/fixture/revoke"}"""),
                "/fixture/revoke" => Revoke(request),
                "/v1/models" => AccountResponse(request, TestServer.Json(Catalogue)),
                "/v1/responses" => AccountResponse(request, EventStream(Delta, Completed)),
                _ => throw new InvalidOperationException("Unexpected fixture route.")
            })
        };

        var options = new OdAiOptions
        {
            IsAppOpenSource = true,
            ChatGptAccount = new("OD.AI Account Qualification", vault)
            {
                OpenBrowserAsync = async (uri, cancellationToken) =>
                {
                    Dictionary<string, string> query = Query(uri.Query);
                    Assert.Equal("auth.openai.com", uri.Host);
                    Assert.Equal("OD.AI Account Qualification", query["agent_name_hint"]);
                    nonce = query["nonce"];
                    challenge = query["code_challenge"];
                    using HttpResponseMessage response = await browser.GetAsync(query["redirect_uri"] +
                        "?code=synthetic-code&client_id=issued-fixture&state=" + query["state"], cancellationToken);
                    response.EnsureSuccessStatusCode();
                }
            },
            EventSink = (item, _) =>
            {
                events.Enqueue(item);
                return ValueTask.CompletedTask;
            }
        };

        await using (OdAiContext context = await server.OpenAsync(options))
        {
            using IChatClient client = await context.CreateChatClientAsync(Target, token);
            Assert.Empty(server.Requests);
            Assert.Equal(0, vault.Accesses);
            Assert.Equal(ChatGptAccountStatus.Disconnected, await context.GetChatGptAccountStatusAsync(Reference, token));
            Assert.Equal(ChatGptAccountStatus.Authorized, await context.SignInWithChatGptAsync(Reference, token));

            ModelCatalogue catalogue = await context.GetModelCatalogueAsync(Target, token);
            Assert.Equal("fixture", Assert.Single(catalogue.Models));
            Assert.Equal("Fixture Model", catalogue.DisplayNames![Target.Model]);
            ChatResponse response = await client.GetResponseAsync(TestServer.Messages, cancellationToken: token);
            Assert.Equal("Hello", response.Text);
            Assert.Equal(ChatFinishReason.Stop, response.FinishReason);

            Assert.True(await context.SignOutOfChatGptAsync(Reference, token));
            Assert.Equal(ChatGptAccountStatus.Disconnected, await context.GetChatGptAccountStatusAsync(Reference, token));
            int requestCount = server.Requests.Count;
            var error = await Assert.ThrowsAsync<OdAiException>(() => context.GetModelCatalogueAsync(Target, token));
            Assert.Equal(OdAiErrorKind.CredentialUnavailable, error.Kind);
            Assert.Equal(requestCount, server.Requests.Count);
        }

        Assert.Equal(2, server.Requests.Count(request => request.Uri.AbsolutePath == "/api/accounts/oauth/token"));
        Assert.Single(server.Requests, request => request.Uri.AbsolutePath == "/v1/responses");
        Assert.Contains(events, item => item.Operation == OdAiOperation.Inference && item.Stage == OdAiStage.Completed);
        string diagnostics = System.Text.Json.JsonSerializer.Serialize(events.ToArray());
        foreach (string privateValue in new[] { "synthetic-code", "fixture-rotated-access", "fixture-initial-refresh", "fixture-subject", TestServer.Messages[0].Text, "Hello" })
            Assert.DoesNotContain(privateValue, diagnostics, StringComparison.Ordinal);

        static HttpResponseMessage Refresh(TestServer.ObservedRequest request)
        {
            Dictionary<string, string> form = Query(request.Body!);
            Assert.Equal("refresh_token", form["grant_type"]);
            Assert.Equal("fixture-initial-refresh", form["refresh_token"]);
            Assert.Equal("issued-fixture", form["client_id"]);
            return TestServer.Json("""{"access_token":"fixture-rotated-access","refresh_token":"fixture-rotated-refresh","token_type":"Bearer","expires_in":3600}""");
        }

        static HttpResponseMessage Revoke(TestServer.ObservedRequest request)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Dictionary<string, string> form = Query(request.Body!);
            Assert.Equal("fixture-rotated-refresh", form["token"]);
            Assert.Equal("issued-fixture", form["client_id"]);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }

        static HttpResponseMessage AccountResponse(TestServer.ObservedRequest request, HttpResponseMessage response)
        {
            Assert.Equal("api.openai.com", request.Uri.Host);
            Assert.Equal("Bearer fixture-rotated-access", request.Authorization);
            return response;
        }
    }

    [Fact]
    public async Task Cancelled_browser_attempt_does_not_replace_an_existing_registration()
    {
        var vault = new Vault();
        vault.Seed("Fixture app", Reference);
        string? previous = vault.Read("Fixture app", Reference);
        using var cancellation = new CancellationTokenSource();
        var server = new TestServer();
        await using OdAiContext context = await server.OpenAsync(Options(vault, openBrowser: (_, _) =>
        {
            cancellation.Cancel();
            return Task.CompletedTask;
        }));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => context.SignInWithChatGptAsync(Reference, cancellation.Token));
        Assert.Empty(server.Requests);
        Assert.Equal(previous, vault.Read("Fixture app", Reference));
    }

    private static OdAiOptions Options(Vault vault, string app = "Fixture app", Func<Uri, CancellationToken, Task>? openBrowser = null) => new()
    {
        IsAppOpenSource = true,
        ChatGptAccount = new(app, vault) { OpenBrowserAsync = openBrowser }
    };

    private static HttpResponseMessage EventStream(params string[] events) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(string.Concat(events.Select(value => $"data: {value}\n\n")), Encoding.UTF8, "text/event-stream")
    };

    private static Dictionary<string, string> Query(string query) => query.TrimStart('?').Split('&').Select(item => item.Split('=', 2))
        .ToDictionary(pair => pair[0], pair => WebUtility.UrlDecode(pair[1]));

    private static HttpResponseMessage Tokens(RSA key, string nonce, string subject, string request, string challenge,
        string scope = "chatgpt.tokens.use.direct", int expiresIn = 3600, string? refresh = null)
    {
        Dictionary<string, string> form = Query(request);
        Assert.Equal("issued-fixture", form["client_id"]);
        Assert.Equal("synthetic-code", form["code"]);
        Assert.Equal(challenge, ChatGptOAuthProtocol.Challenge(form["code_verifier"]));
        string header = ChatGptOAuthProtocol.Encode(Encoding.UTF8.GetBytes("""{"alg":"RS256","kid":"fixture"}"""));
        var claims = new JsonObject
        {
            ["iss"] = ChatGptOAuthProtocol.Issuer, ["aud"] = "issued-fixture", ["sub"] = subject,
            ["nonce"] = nonce, ["exp"] = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds()
        };
        string payload = header + "." + ChatGptOAuthProtocol.Encode(Encoding.UTF8.GetBytes(claims.ToJsonString()));
        string signature = ChatGptOAuthProtocol.Encode(key.SignData(Encoding.ASCII.GetBytes(payload), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        return TestServer.Json(new JsonObject
        {
            ["access_token"] = "synthetic-access", ["token_type"] = "Bearer", ["expires_in"] = expiresIn,
            ["scope"] = scope, ["id_token"] = payload + "." + signature, ["refresh_token"] = refresh
        }.ToJsonString());
    }

    private static HttpResponseMessage Keys(RSA key)
    {
        RSAParameters parameters = key.ExportParameters(false);
        return TestServer.Json(new JsonObject { ["keys"] = new JsonArray(new JsonObject
        {
            ["kid"] = "fixture", ["kty"] = "RSA", ["n"] = ChatGptOAuthProtocol.Encode(parameters.Modulus!),
            ["e"] = ChatGptOAuthProtocol.Encode(parameters.Exponent!)
        }) }.ToJsonString());
    }

    private sealed class Vault(Vault.Backend? storage = null, bool globalLease = false) : IChatGptAccountVault
    {
        private int _accesses;
        internal Backend Storage { get; } = storage ?? new();
        internal int Accesses => _accesses;
        internal bool HideRotatedRecord { get; set; }
        internal TaskCompletionSource LeaseContended { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async ValueTask<IAsyncDisposable> AcquireLeaseAsync(string applicationName, string? reference, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _accesses);
            var key = globalLease ? (string.Empty, null) : (applicationName, reference);
            SemaphoreSlim gate = Storage.Gates.GetOrAdd(key, static _ => new SemaphoreSlim(1));
            Task acquired = gate.WaitAsync(cancellationToken);
            if (!acquired.IsCompleted)
                LeaseContended.TrySetResult();
            await acquired.ConfigureAwait(false);
            return new Lease(gate);
        }

        public string? Read(string applicationName, string? reference)
        {
            Interlocked.Increment(ref _accesses);
            string? stored = Storage.Records.GetValueOrDefault((applicationName, reference));
            return HideRotatedRecord && stored?.Contains("synthetic-rotated", StringComparison.Ordinal) == true ? null : stored;
        }

        public void Write(string applicationName, string? reference, string value)
        {
            Interlocked.Increment(ref _accesses);
            Storage.Records[(applicationName, reference)] = value;
        }

        public void Remove(string applicationName, string? reference) => Storage.Records.TryRemove((applicationName, reference), out _);

        internal void Seed(string app, string reference, string scope = "chatgpt.tokens.use.direct", long expiry = 4102444800) =>
            Storage.Records[(app, reference)] = new JsonObject
            {
                ["access_token"] = "synthetic-access", ["refresh_token"] = "synthetic-refresh", ["expires_at"] = expiry,
                ["client_id"] = "issued-fixture", ["subject"] = "fixture-subject", ["scope"] = scope
            }.ToJsonString();

        internal sealed class Backend
        {
            internal ConcurrentDictionary<(string, string?), string> Records { get; } = new();
            internal ConcurrentDictionary<(string, string?), SemaphoreSlim> Gates { get; } = new();
        }

        private sealed class Lease(SemaphoreSlim gate) : IAsyncDisposable
        {
            public ValueTask DisposeAsync()
            {
                gate.Release();
                return ValueTask.CompletedTask;
            }
        }
    }

    private sealed class ImportedProfileStore(ChatTarget target) : IChatProfileStore
    {
        public Task<ChatProfile?> LoadAsync(string alias, CancellationToken cancellationToken) =>
            Task.FromResult<ChatProfile?>(new ChatProfile(alias, 1, target));

        public Task<ChatProfile> SaveAsync(string alias, ChatTarget target, long? expectedRevision, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Unexpected write to an imported profile.");
    }
}
