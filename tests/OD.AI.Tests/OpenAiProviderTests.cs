using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Verifies authentication, destinations, catalogue, and request options for LOT-002.</summary>
public sealed class OpenAiProviderTests
{
    internal static readonly ChatTarget Official = new(ChatProvider.OpenAi, "fixture-official")
    {
        Authentication = ChatAuthentication.ApiKey,
        CredentialReference = "official-ref"
    };
    internal static readonly ChatTarget Compatible = new(ChatProvider.OpenAiCompatible, "fixture-compatible")
    {
        Endpoint = new Uri("https://compat.example/tenant/v1")
    };
    internal const string Full = """{"id":"f","model":"fixture","choices":[{"index":0,"message":{"role":"assistant","content":"Hello"},"finish_reason":"stop"}]}""";

    [Fact]
    public async Task Official_key_compatible_key_and_anonymous_mode_are_independent()
    {
        var server = Server();
        var resolved = new ConcurrentQueue<string>();
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) =>
            {
                resolved.Enqueue(reference);
                return ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, "fake-" + reference));
            }
        });
        using IChatClient official = await context.CreateChatClientAsync(Official);
        using IChatClient anonymous = await context.CreateChatClientAsync(Compatible);
        using IChatClient secured = await context.CreateChatClientAsync(Compatible with
        {
            Authentication = ChatAuthentication.ApiKey,
            CredentialReference = "other-ref",
            Endpoint = new Uri("https://secured.example/v1/")
        });

        Assert.Empty(resolved);
        Assert.Empty(server.Requests);
        var results = await Task.WhenAll(official.GetResponseAsync(TestServer.Messages), anonymous.GetResponseAsync(TestServer.Messages),
            secured.GetResponseAsync(TestServer.Messages));
        Assert.All(results, value => Assert.Equal("Hello", value.Text));

        var requests = server.Requests.ToDictionary(value => value.Uri.Host);
        Assert.Equal("Bearer fake-official-ref", requests["api.openai.com"].Authorization);
        Assert.Equal("/v1/chat/completions", requests["api.openai.com"].Uri.AbsolutePath);
        Assert.Null(requests["compat.example"].Authorization);
        Assert.Equal("/tenant/v1/chat/completions", requests["compat.example"].Uri.AbsolutePath);
        Assert.Equal("Bearer fake-other-ref", requests["secured.example"].Authorization);
        Assert.Equal(new[] { "official-ref", "other-ref" }, resolved.OrderBy(value => value, StringComparer.Ordinal));
    }

    [Fact]
    public async Task One_chat_client_resolves_a_separate_key_for_each_overlapping_request()
    {
        var server = Server();
        var firstResolution = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        int resolutions = 0;
        await using var context = await server.OpenAsync(new OdAiOptions
        {
            CredentialResolver = async (_, token) =>
            {
                int attempt = Interlocked.Increment(ref resolutions);
                if (attempt == 1)
                {
                    firstResolution.SetResult();
                    await releaseFirst.Task.WaitAsync(token);
                }

                return new OdAiCredential(OdAiCredentialKind.ApiKey, $"fake-key-{attempt}");
            }
        });
        using IChatClient client = await context.CreateChatClientAsync(Official);
        Assert.Equal(0, resolutions);

        Task<ChatResponse> first = client.GetResponseAsync("first", cancellationToken: deadline.Token);
        await firstResolution.Task.WaitAsync(deadline.Token);
        ChatResponse second = await client.GetResponseAsync("second", cancellationToken: deadline.Token);
        releaseFirst.SetResult();
        Assert.Equal("Hello", second.Text);
        Assert.Equal("Hello", (await first).Text);

        Assert.Equal(2, resolutions);
        var requests = server.Requests.ToDictionary(request => request.Json().GetProperty("messages")[0].GetProperty("content").GetString()!);
        Assert.Equal("Bearer fake-key-1", requests["first"].Authorization);
        Assert.Equal("Bearer fake-key-2", requests["second"].Authorization);
    }

    [Fact]
    public async Task Missing_keys_wrong_credential_kind_and_resolver_errors_stop_before_http()
    {
        var server = Server();
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) => reference switch
            {
                "session" => ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.AccountSession, "sensitive-session")),
                "failing" => throw new InvalidOperationException("sensitive-resolver-data"),
                _ => ValueTask.FromResult<OdAiCredential?>(null)
            }
        });
        foreach (string reference in new[] { "session", "failing", "not-found" })
        {
            using IChatClient client = await context.CreateChatClientAsync(Official with { CredentialReference = reference });
            var error = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages));
            Assert.Equal(OdAiErrorKind.CredentialUnavailable, error.Kind);
            Assert.DoesNotContain("sensitive", error.ToString());
        }

        await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync(Official with { CredentialReference = null }));
        await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync(Official with { Authentication = ChatAuthentication.None }));
        await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync(Official with { CredentialReference = "openai-account-fixture" }));
        await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync(Compatible with { CredentialReference = "wrong" }));
        await Assert.ThrowsAsync<OdAiException>(() => OdAi.CreateChatClientAsync(Official));
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Endpoint_validation_and_redirect_never_send_secrets_to_a_different_origin()
    {
        var server = Server();
        server.Reply = (_, _) =>
        {
            var response = TestServer.Json("redirect fixture", HttpStatusCode.TemporaryRedirect);
            response.Headers.Location = new Uri("https://other.example/out");
            return Task.FromResult(response);
        };
        await using var context = await server.OpenAsync(new()
        {
            AllowPrivateHttp = true,
            CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, "fake-api-key"))
        });
        ChatTarget secured = Compatible with { Authentication = ChatAuthentication.ApiKey, CredentialReference = "test-ref" };
        foreach (var target in new[]
        {
            Official with { Endpoint = new Uri("https://other.example/v1/") },
            Official with { Endpoint = new Uri("https://api.openai.com/other/") },
            Compatible with { Endpoint = new Uri("https://api.openai.com/v1/") },
            Compatible with { Endpoint = new Uri("https://compat.example/base%2Fother/") },
            Compatible with { Endpoint = new Uri("https://compat.example/v1?secret=x") },
            Compatible with { Endpoint = new Uri("http://public.example/v1/") },
            Compatible with { Endpoint = null },
            secured with { Endpoint = new Uri("http://192.168.10.1/v1/") }
        })
        {
            var rejected = await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync(target));
            Assert.Equal(OdAiErrorKind.InvalidConfiguration, rejected.Kind);
        }

        Assert.Empty(server.Requests);
        using IChatClient client = await context.CreateChatClientAsync(secured);
        var redirect = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages));
        Assert.Equal(HttpStatusCode.TemporaryRedirect, redirect.StatusCode);
        var request = Assert.Single(server.Requests);
        Assert.Equal("compat.example", request.Uri.Host);
        Assert.Equal("Bearer fake-api-key", request.Authorization);
        Assert.DoesNotContain("other.example", redirect.ToString());
    }

    [Fact]
    public async Task Private_cleartext_requires_opt_in_but_loopback_client_auth_is_explicit()
    {
        var server = Server();
        var target = Compatible with { Endpoint = new Uri("http://192.168.10.1/v1/") };
        await using var defaultContext = await server.OpenAsync();
        await Assert.ThrowsAsync<OdAiException>(() => defaultContext.CreateChatClientAsync(target));
        await using var allowedContext = await server.OpenAsync(new()
        {
            AllowPrivateHttp = true,
            CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, "fake-local-key"))
        });
        using IChatClient privateClient = await allowedContext.CreateChatClientAsync(target);
        using IChatClient loopback = await allowedContext.CreateChatClientAsync(Compatible with
        {
            Endpoint = new Uri("http://localhost:1234/v1/"),
            Authentication = ChatAuthentication.ApiKey,
            CredentialReference = "local"
        });
        await privateClient.GetResponseAsync(TestServer.Messages);
        await loopback.GetResponseAsync(TestServer.Messages);
        var requests = server.Requests.ToArray();
        Assert.Equal("192.168.10.1", requests[0].Uri.Host);
        Assert.Null(requests[0].Authorization);
        Assert.Equal("127.0.0.1", requests[1].Uri.Host);
        Assert.Equal("Bearer fake-local-key", requests[1].Authorization);
    }

    [Fact]
    public async Task Reachability_catalogue_and_explicit_model_do_not_depend_on_each_other()
    {
        var server = Server();
        server.Reply = (request, _) => Task.FromResult(request.Method == HttpMethod.Head
            ? TestServer.Json("", HttpStatusCode.MethodNotAllowed)
            : request.Method == HttpMethod.Get
                ? TestServer.Json("fixture unavailable", HttpStatusCode.NotFound)
                : TestServer.Json(Full));
        await using var context = await server.OpenAsync();

        Assert.True(await context.TestConnectionAsync(Compatible));
        Assert.Equal(ModelCatalogueStatus.Unsupported, (await context.GetModelCatalogueAsync(Compatible)).Status);
        Assert.Equal(OdAiErrorKind.DiscoveryUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() => context.DiscoverModelsAsync(Compatible))).Kind);
        using IChatClient client = await context.CreateChatClientAsync(Compatible);
        Assert.Equal("Hello", (await client.GetResponseAsync(TestServer.Messages)).Text);
        var paths = server.Requests.Select(value => value.Uri.AbsolutePath).ToArray();
        Assert.Equal(new[] { "/tenant/v1/", "/tenant/v1/models", "/tenant/v1/models", "/tenant/v1/chat/completions" }, paths);
    }

    [Theory]
    [InlineData("""{"data":[]}""", HttpStatusCode.OK, ModelCatalogueStatus.Available, null)]
    [InlineData("", HttpStatusCode.NotImplemented, ModelCatalogueStatus.Unsupported, null)]
    [InlineData("busy", HttpStatusCode.ServiceUnavailable, null, OdAiErrorKind.ProviderFailure)]
    [InlineData("""{"unexpected":[]}""", HttpStatusCode.OK, null, OdAiErrorKind.InvalidResponse)]
    [InlineData("raw sensitive response", HttpStatusCode.OK, null, OdAiErrorKind.InvalidResponse)]
    public async Task Catalogue_distinguishes_empty_unsupported_and_failed(string body, HttpStatusCode status,
        ModelCatalogueStatus? expectedStatus, OdAiErrorKind? expectedError)
    {
        var server = Server();
        server.Reply = (_, _) => Task.FromResult(TestServer.Json(body, status));
        await using var context = await server.OpenAsync();

        if (expectedError.HasValue)
        {
            var error = await Assert.ThrowsAsync<OdAiException>(() => context.GetModelCatalogueAsync(Compatible));
            Assert.Equal(expectedError, error.Kind);
            Assert.DoesNotContain("raw sensitive", error.ToString());
        }
        else
        {
            ModelCatalogue catalogue = await context.GetModelCatalogueAsync(Compatible);
            Assert.Equal(expectedStatus, catalogue.Status);
            Assert.Empty(catalogue.Models);
        }
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Model_capabilities_are_classified_without_inference()
    {
        var server = Server();
        await using var context = await server.OpenAsync();
        var official = await context.GetChatCapabilitiesAsync(Official);
        var compatible = await context.GetChatCapabilitiesAsync(Compatible);
        Assert.Equal(CapabilityStatus.Supported, official.Chat.Status);
        Assert.Equal(CapabilityStatus.Unknown, compatible.ModelDiscovery.Status);
        Assert.Equal(CapabilityStatus.Unsupported, compatible.ToolCalling.Status);
        Assert.Contains("not every model", official.Chat.Provenance);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Options_treat_omitted_zero_and_false_as_distinct_and_fix_the_model()
    {
        var server = Server();
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, "fake-fixture"))
        });
        using IChatClient official = await context.CreateChatClientAsync(Official with
        {
            Defaults = new ChatOptions { Temperature = 0.6f, MaxOutputTokens = 250 }
        });
        using IChatClient compatible = await context.CreateChatClientAsync(Compatible);
        await official.GetResponseAsync(TestServer.Messages, new ChatOptions
        {
            Temperature = 0,
            AdditionalProperties = new() { ["openai.store"] = false }
        });
        await compatible.GetResponseAsync(TestServer.Messages, new ChatOptions { MaxOutputTokens = 160 });
        await Assert.ThrowsAsync<OdAiException>(() => compatible.GetResponseAsync(TestServer.Messages,
            new ChatOptions { ModelId = "different-model" }));
        await Assert.ThrowsAsync<OdAiException>(() => compatible.GetResponseAsync(TestServer.Messages,
            new ChatOptions { AdditionalProperties = new() { ["unknown.option"] = 1 } }));

        var json = server.Requests.Select(value => value.Json()).ToArray();
        Assert.Equal(2, json.Length);
        Assert.Equal("fixture-official", json[0].GetProperty("model").GetString());
        Assert.Equal(0, json[0].GetProperty("temperature").GetDouble());
        Assert.False(json[0].GetProperty("store").GetBoolean());
        Assert.Equal(250, json[0].GetProperty("max_completion_tokens").GetInt32());
        Assert.False(json[0].TryGetProperty("top_p", out _));
        Assert.False(json[0].TryGetProperty("max_tokens", out _));
        Assert.Equal(160, json[1].GetProperty("max_tokens").GetInt32());
        Assert.False(json[1].TryGetProperty("store", out _));
        Assert.False(json[1].TryGetProperty("temperature", out _));
    }

    internal static TestServer Server() => new() { Reply = (_, _) => Task.FromResult(TestServer.Json(Full)) };
}

