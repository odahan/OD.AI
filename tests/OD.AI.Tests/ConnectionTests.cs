using System.Net;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Verifies fixed targets, separate provider operations, and memory-profile semantics.</summary>
public sealed class ConnectionTests
{
    [Fact]
    public async Task Default_target_requires_no_traffic_before_inference()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "test"));
        Assert.Empty(server.Requests);
        ChatResponse result = await client.GetResponseAsync(TestServer.Messages);

        Assert.Equal("Hello", result.Text);
        var request = Assert.Single(server.Requests);
        Assert.Equal(new Uri("http://127.0.0.1:11434/api/chat"), request.Uri);
        Assert.Equal("test", request.Json().GetProperty("model").GetString());
        Assert.False(request.Json().GetProperty("stream").GetBoolean());
        Assert.False(request.Json().TryGetProperty("keep_alive", out _));
        Assert.False(request.Json().TryGetProperty("options", out _));
        Assert.False(request.Json().TryGetProperty("think", out _));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Ollama_returns_thinking_as_separate_reasoning_content(bool stream)
    {
        var server = new TestServer
        {
            Reply = (_, _) => Task.FromResult(stream
                ? TestServer.Stream(
                    """{"message":{"role":"assistant","thinking":"First"},"done":false}""",
                    """{"message":{"role":"assistant","thinking":" step"},"done":false}""",
                    """{"message":{"role":"assistant","thinking":"","content":"Answer"},"done":true}""")
                : TestServer.Json(
                    """{"message":{"role":"assistant","thinking":"First step","content":"Answer"},"done":true}"""))
        };
        await using var context = await server.OpenAsync();
        using IChatClient client = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "test"));
        var options = new ChatOptions { AdditionalProperties = new() { ["ollama.think"] = true } };

        if (stream)
        {
            var updates = new List<ChatResponseUpdate>();
            await foreach (var update in client.GetStreamingResponseAsync(TestServer.Messages, options))
                updates.Add(update);

            Assert.Collection(updates,
                first =>
                {
                    Assert.True(string.IsNullOrEmpty(first.Text));
                    Assert.Equal("First", Assert.IsType<TextReasoningContent>(Assert.Single(first.Contents)).Text);
                },
                second => Assert.Equal(" step", Assert.IsType<TextReasoningContent>(Assert.Single(second.Contents)).Text),
                last => Assert.Equal("Answer", Assert.IsType<TextContent>(Assert.Single(last.Contents)).Text));
        }
        else
        {
            ChatResponse response = await client.GetResponseAsync(TestServer.Messages, options);
            Assert.Equal("Answer", response.Text);
            var reasoning = Assert.Single(Assert.Single(response.Messages).Contents.OfType<TextReasoningContent>());
            Assert.Equal("First step", reasoning.Text);
        }

        Assert.True(Assert.Single(server.Requests).Json().GetProperty("think").GetBoolean());
    }

    [Fact]
    public async Task Two_explicit_hosts_are_kept_distinct_and_discovery_never_generates()
    {
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(request.Uri.AbsolutePath switch
            {
                "/a/" => TestServer.Json("{}"),
                "/a/api/tags" => TestServer.Json("""{"models":[]}"""),
                "/b/api/tags" => TestServer.Json("""{"models":[{"name":"test"},{"model":"second"},{"name":"test"}]}"""),
                "/b/api/chat" => TestServer.Json("sensitive error", HttpStatusCode.NotFound),
                _ => throw new InvalidOperationException("Unexpected path.")
            })
        };
        await using var context = await server.OpenAsync();
        var first = new ChatTarget(ChatProvider.Ollama, "test") { Endpoint = new("https://a.example/a") };
        var second = first with { Endpoint = new("https://b.example/b") };

        Assert.True(await context.TestConnectionAsync(first));
        Assert.Empty(await context.DiscoverModelsAsync(first));
        Assert.Equal(new[] { "second", "test" }, await context.DiscoverModelsAsync(second));
        Assert.All(server.Requests, request => Assert.Equal(HttpMethod.Get, request.Method));

        using IChatClient client = await context.CreateChatClientAsync(second);
        var error = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages));
        Assert.Equal(OdAiErrorKind.ModelNotFound, error.Kind);
        Assert.DoesNotContain("sensitive error", error.ToString());
        var requests = server.Requests.ToArray();
        Assert.Equal(4, requests.Length);
        Assert.Equal(new Uri("https://b.example/b/api/chat"), requests[^1].Uri);
    }

    [Theory]
    [InlineData("https://name:secret@a.example/")]
    [InlineData("https://a.example/?token=secret")]
    [InlineData("http://public.example/")]
    [InlineData("http://192.168.0.10:11434/")]
    [InlineData("ftp://a.example/")]
    public async Task Prohibited_targets_never_reach_the_transport(string endpoint)
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        var target = new ChatTarget(ChatProvider.Ollama, "test") { Endpoint = new(endpoint) };
        var error = await Assert.ThrowsAsync<OdAiException>(() => context.DiscoverModelsAsync(target));
        Assert.Equal(OdAiErrorKind.InvalidConfiguration, error.Kind);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Private_http_requires_opt_in_and_a_literal_private_address()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new() { AllowPrivateHttp = true });
        var target = new ChatTarget(ChatProvider.Ollama, "test") { Endpoint = new("http://192.168.0.10:11434/") };
        using IChatClient client = await context.CreateChatClientAsync(target);
        Assert.Equal("Hello", (await client.GetResponseAsync(TestServer.Messages)).Text);
        Assert.Equal("192.168.0.10", Assert.Single(server.Requests).Uri.Host);
        var error = await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync(
            target with { Endpoint = new("http://public.example/") }));
        Assert.Equal(OdAiErrorKind.InvalidConfiguration, error.Kind);
    }

    [Theory]
    [InlineData("{}", HttpStatusCode.OK, OdAiErrorKind.InvalidResponse)]
    [InlineData("private body", HttpStatusCode.ServiceUnavailable, OdAiErrorKind.ProviderFailure)]
    [InlineData("redirect", HttpStatusCode.TemporaryRedirect, OdAiErrorKind.ProviderFailure)]
    public async Task Catalogue_error_is_not_an_empty_catalogue(string body, HttpStatusCode status, OdAiErrorKind kind)
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(body, status)) };
        await using var context = await server.OpenAsync();
        var error = await Assert.ThrowsAsync<OdAiException>(() =>
            context.DiscoverModelsAsync(new(ChatProvider.Ollama, "test")));
        Assert.Equal(kind, error.Kind);
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Memory_aliases_are_snapshots_and_explicit_zero_and_false_win()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync();
        var defaults = new ChatOptions { Temperature = 0.25f, MaxOutputTokens = 48 };
        var target = new ChatTarget(ChatProvider.Ollama, "test") { Defaults = defaults };
        await context.SetMemoryProfileAsync("profile", target);
        defaults.MaxOutputTokens = 99;

        using IChatClient oldClient = await context.CreateChatClientAsync("profile");
        await context.SetMemoryProfileAsync("profile", target with { Model = "updated", Defaults = null });
        using IChatClient updatedClient = await context.CreateChatClientAsync("profile");
        var request = new ChatOptions
        {
            Temperature = 0,
            AdditionalProperties = new() { ["ollama.think"] = false }
        };
        await Task.WhenAll(oldClient.GetResponseAsync(TestServer.Messages, request),
            updatedClient.GetResponseAsync(TestServer.Messages));

        var bodies = server.Requests.Select(value => value.Json()).ToArray();
        var original = Assert.Single(bodies, value => value.GetProperty("model").GetString() == "test");
        Assert.False(original.GetProperty("think").GetBoolean());
        Assert.Equal(0, original.GetProperty("options").GetProperty("temperature").GetDouble());
        Assert.Equal(48, original.GetProperty("options").GetProperty("num_predict").GetInt32());
        Assert.False(original.GetProperty("options").TryGetProperty("top_p", out _));
        var updated = Assert.Single(bodies, value => value.GetProperty("model").GetString() == "updated");
        Assert.False(updated.TryGetProperty("options", out _));

        var error = await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync("absent"));
        Assert.Equal(OdAiErrorKind.ProfileNotFound, error.Kind);
        Assert.Equal(2, server.Requests.Count);
    }
}

