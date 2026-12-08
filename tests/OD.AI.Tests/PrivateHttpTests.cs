using System.Net;
using System.Net.Sockets;
using System.Text;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Exercises the private HTTP opt-in and DNS pinning without external DNS or network access.</summary>
public sealed class PrivateHttpTests
{
    private const string Host = "private-fixture.invalid";
    private static readonly ChatTarget Target = new(ChatProvider.OpenAiCompatible, "fixture")
    {
        Endpoint = new Uri($"http://{Host}/")
    };

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Private_http_hostnames_require_both_flags_and_anonymous_access(bool allowHttp, bool allowHostnames)
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new OdAiOptions
        {
            AllowPrivateHttp = allowHttp,
            AllowPrivateHttpHostNames = allowHostnames
        });

        if (allowHttp && allowHostnames)
            await context.ValidateTargetAsync(Target);
        else
            Assert.Equal(OdAiErrorKind.InvalidConfiguration,
                (await Assert.ThrowsAsync<OdAiException>(() => context.ValidateTargetAsync(Target))).Kind);

        var authenticated = Target with { Authentication = ChatAuthentication.ApiKey, CredentialReference = "fixture-key" };
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => context.ValidateTargetAsync(authenticated))).Kind);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Pinned_http_connection_uses_the_checked_loopback_address_and_preserves_the_host()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        Uri endpoint = new($"http://{Host}:{port}/");
        using var client = CreatePinnedClient(endpoint, [IPAddress.Loopback]);

        Task reply = RespondAsync();
        using HttpResponseMessage response = await client.GetAsync(endpoint, deadline.Token);
        await reply;
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        async Task RespondAsync()
        {
            using TcpClient connection = await listener.AcceptTcpClientAsync(deadline.Token);
            using NetworkStream stream = connection.GetStream();
            using var reader = new StreamReader(stream, leaveOpen: true);
            Assert.Equal("GET / HTTP/1.1", await reader.ReadLineAsync(deadline.Token));
            var headers = new List<string>();
            while (await reader.ReadLineAsync(deadline.Token) is { Length: > 0 } header)
                headers.Add(header);
            Assert.Contains($"Host: {Host}:{port}", headers, StringComparer.OrdinalIgnoreCase);
            await stream.WriteAsync(
                Encoding.ASCII.GetBytes("HTTP/1.1 204 No Content\r\nConnection: close\r\n\r\n"), deadline.Token);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Pinned_http_rejects_empty_or_mixed_address_sets_before_connecting(bool mixed)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        Uri endpoint = new($"http://{Host}:{port}/");
        IPAddress[] addresses = mixed ? [IPAddress.Loopback, IPAddress.Any] : [];
        using var client = CreatePinnedClient(endpoint, addresses);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(endpoint, deadline.Token));
        Assert.Contains("did not resolve exclusively to private addresses", error.ToString());
        Assert.False(listener.Pending());
    }

    private static HttpClient CreatePinnedClient(Uri endpoint, IPAddress[] addresses)
    {
        ResolvedTarget resolved = ResolvedTarget.Create(Target with { Endpoint = endpoint },
            allowPrivateHttp: true, allowPrivateHttpHostNames: true);
        var factory = ProviderFactory.PinPrivateHttp(resolved, ProviderFactory.CreateBoundedHandler, (host, _) =>
        {
            Assert.Equal(Host, host);
            return Task.FromResult(addresses);
        });
        return new HttpClient(factory());
    }
}
