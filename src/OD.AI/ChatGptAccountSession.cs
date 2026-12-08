using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OD.AI;

/// <summary>Owns the OAuth sequence and serializes changes to each protected account registration.</summary>
internal sealed class ChatGptAccountSession
{
    private static readonly string[] TokenFields = ["access_token", "refresh_token", "id_token", "scope", "expires_at"];
    private static readonly TimeSpan CatalogueLifetime = TimeSpan.FromMinutes(5);
    private readonly ChatGptAccountOptions _options;
    private readonly Func<HttpMessageHandler> _handlerFactory;
    private readonly ConcurrentDictionary<string, CatalogueSlot> _catalogues = new(StringComparer.Ordinal);

    internal ChatGptAccountSession(ChatGptAccountOptions options, Func<HttpMessageHandler> handlerFactory)
    {
        if (string.IsNullOrWhiteSpace(options.ApplicationName) || options.Vault is null)
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Specify an application name and a protected ChatGPT vault.");
        _options = options;
        _handlerFactory = handlerFactory;
    }

    internal Task<ChatGptAccountStatus> StatusAsync(string reference, CancellationToken token) =>
        WithRegistrationAsync(reference, (key, _) => Task.FromResult(Status(Read(key))), token);

    internal async Task<ChatGptAccountStatus> SignInAsync(string reference, CancellationToken token)
    {
        ValidateReference(reference);
        string hostId = await GetHostIdAsync(token).ConfigureAwait(false);
        return await WithRegistrationAsync(reference, (key, ct) => AuthorizeAsync(key, hostId, ct), token).ConfigureAwait(false);
    }

    internal Task<bool> SignOutAsync(string reference, CancellationToken token) =>
        WithRegistrationAsync(reference, RevokeAsync, token);

    /// <summary>Shares a catalogue across clients with the same registration and access token.</summary>
    internal async Task<(string Access, ModelCatalogue Catalogue)> GetCatalogueAsync(string reference, bool refresh,
        Func<string, CancellationToken, Task<ModelCatalogue>> readCatalogue, CancellationToken token)
    {
        CatalogueSlot slot = _catalogues.GetOrAdd(reference, static _ => new CatalogueSlot());
        await slot.Gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            string access = await WithRegistrationAsync(reference, GetOrRefreshAsync, token).ConfigureAwait(false);
            byte[] fingerprint = SHA256.HashData(Encoding.UTF8.GetBytes(access));
            if (!refresh && slot.Snapshot is { } cached &&
                Stopwatch.GetElapsedTime(cached.FetchedAt) < CatalogueLifetime &&
                CryptographicOperations.FixedTimeEquals(fingerprint, cached.TokenFingerprint))
                return (access, cached.Catalogue);

            slot.Snapshot = null;
            ModelCatalogue catalogue = await readCatalogue(access, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            slot.Snapshot = new(fingerprint, catalogue, Stopwatch.GetTimestamp());
            return (access, catalogue);
        }
        finally
        {
            slot.Gate.Release();
        }
    }

    /// <summary>Clears the rejected credentials if the protected record still has the access token used by the request.</summary>
    internal Task InvalidateRejectedAccessTokenAsync(string reference, string rejectedToken, CancellationToken token) =>
        WithRegistrationAsync(reference, (key, _) =>
        {
            JsonObject record = Read(key);
            bool matches = string.Equals((string?)record["access_token"], rejectedToken, StringComparison.Ordinal);
            if (matches)
                RemoveCredentials(key, record);
            return Task.FromResult(matches);
        }, token);

    private async Task<ChatGptAccountStatus> AuthorizeAsync(string key, string hostId, CancellationToken token)
    {
        JsonObject record = Read(key);
        string? clientId = (string?)record["client_id"];
        string state = ChatGptOAuthProtocol.RandomValue();
        string nonce = ChatGptOAuthProtocol.RandomValue();
        string verifier = ChatGptOAuthProtocol.RandomValue();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromMinutes(15));
        using var callback = new ChatGptLoopbackCallback();
        Task<Uri> pending = callback.ReceiveAsync(deadline.Token);
        try
        {
            string url = ChatGptOAuthProtocol.AuthorizationUrl(callback.RedirectUri, hostId, state, nonce, verifier,
                _options.ApplicationName, clientId);
            if ((string?)record["id_token"] is { } hint)
                url += "&id_token_hint=" + Uri.EscapeDataString(hint);
            if (clientId is not null && Status(record) != ChatGptAccountStatus.Authorized)
                url += "&prompt=consent";

            deadline.Token.ThrowIfCancellationRequested();
            if (_options.OpenBrowserAsync is { } openBrowser)
                await openBrowser(new Uri(url), deadline.Token).WaitAsync(deadline.Token).ConfigureAwait(false);
            else
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
            Uri returned = await pending.ConfigureAwait(false);
            var authorization = ChatGptOAuthProtocol.ValidateCallback(returned, callback.RedirectUri, state, clientId);
            using HttpClient http = CreateClient();
            JsonObject tokens = await ExchangeAsync(http, new()
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = authorization.ClientId,
                ["code"] = authorization.Code,
                ["code_verifier"] = verifier,
                ["redirect_uri"] = callback.RedirectUri,
                ["resource"] = ChatGptOAuthProtocol.Resource
            }, deadline.Token).ConfigureAwait(false);
            string subject = await ValidateIdentityAsync(http, tokens, authorization.ClientId, nonce, deadline.Token).ConfigureAwait(false);
            EnsureSameSubject(record, subject);
            ClearTokens(record);
            ApplyTokens(record, tokens);
            record["client_id"] = authorization.ClientId;
            record["subject"] = subject;
            record["host_id"] = hostId;
            deadline.Token.ThrowIfCancellationRequested();
            Write(key, record);
            _catalogues.TryRemove(key, out _);
            return Status(record);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new OdAiException(OdAiErrorKind.Timeout, "Sign in with ChatGPT exceeded its deadline.");
        }
        finally
        {
            deadline.Cancel();
            callback.Dispose();
            try { await pending.ConfigureAwait(false); }
            catch (Exception) { }
        }
    }

    private async Task<string> GetOrRefreshAsync(string key, CancellationToken token)
    {
        JsonObject record = Read(key);
        if (Status(record) != ChatGptAccountStatus.Authorized ||
            (string?)record["client_id"] is not { Length: > 0 } clientId ||
            (string?)record["subject"] is not { Length: > 0 })
            throw Reconnect();

        if ((long?)record["expires_at"] <= DateTimeOffset.UtcNow.AddMinutes(1).ToUnixTimeSeconds() ||
            record["expires_at"] is null)
        {
            if ((string?)record["refresh_token"] is not { Length: > 0 } refresh)
                throw Reconnect();

            using HttpClient http = CreateClient();
            try
            {
                JsonObject tokens = await ExchangeAsync(http, new()
                {
                    ["grant_type"] = "refresh_token",
                    ["client_id"] = clientId,
                    ["refresh_token"] = refresh,
                    ["resource"] = ChatGptOAuthProtocol.Resource
                }, token).ConfigureAwait(false);
                if (tokens["id_token"] is not null)
                {
                    string subject = await ValidateIdentityAsync(http, tokens, clientId, null, CancellationToken.None).ConfigureAwait(false);
                    EnsureSameSubject(record, subject);
                }
                ApplyTokens(record, tokens);
                Write(key, record);
            }
            catch (OpenAiAccountException error) when (error.Code is not null)
            {
                RemoveCredentials(key, record);
                throw Reconnect();
            }
            if (Status(record) != ChatGptAccountStatus.Authorized)
                throw Reconnect();
        }

        token.ThrowIfCancellationRequested();
        return (string)record["access_token"]!;
    }

    private async Task<bool> RevokeAsync(string key, CancellationToken token)
    {
        JsonObject record = Read(key);
        if (record["access_token"] is null && record["refresh_token"] is null)
            return false;

        try
        {
            if ((string?)record["refresh_token"] is not { Length: > 0 } refresh)
                return false;

            using HttpClient http = CreateClient();
            JsonObject metadata = await ReadJsonAsync(http, "/.well-known/openid-configuration", token).ConfigureAwait(false);
            if (!Uri.TryCreate((string?)metadata["revocation_endpoint"], UriKind.Absolute, out Uri? endpoint) ||
                endpoint.GetLeftPart(UriPartial.Authority) != ChatGptOAuthProtocol.Issuer || endpoint.UserInfo.Length != 0 ||
                endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0)
                return false;

            using var body = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["token"] = refresh,
                ["token_type_hint"] = "refresh_token",
                ["client_id"] = (string)record["client_id"]!
            });
            using HttpResponseMessage response = await http.PostAsync(endpoint, body, token).ConfigureAwait(false);
            return response.StatusCode == HttpStatusCode.OK;
        }
        catch (Exception error) when (error is HttpRequestException or IOException or JsonException or OperationCanceledException or OpenAiAccountException)
        {
            return false;
        }
        finally
        {
            RemoveCredentials(key, record);
        }
    }

    private async Task<T> WithRegistrationAsync<T>(string reference, Func<string, CancellationToken, Task<T>> action, CancellationToken token)
    {
        ValidateReference(reference);

        try
        {
            return await UseVaultLeaseAsync(reference, () => action(reference, token), token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is OpenAiAccountException or JsonException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            throw new OdAiException(OdAiErrorKind.AccessDenied, "ChatGPT authorization could not be verified. Sign in again from the application.");
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            throw new OdAiException(OdAiErrorKind.Transport, "The ChatGPT authorization service could not be reached.");
        }
    }

    private static void ValidateReference(string reference)
    {
        if (string.IsNullOrWhiteSpace(reference) || reference.Any(char.IsControl))
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Specify an opaque ChatGPT account reference.");
    }

    private Task<string> GetHostIdAsync(CancellationToken token) => UseVaultLeaseAsync(null, () =>
    {
        JsonObject host = Read(null);
        if (host["host_id"] is { } stored)
        {
            if (stored is JsonValue value && value.TryGetValue<string>(out string? previous) && previous is not null)
                return Task.FromResult(previous);
            throw new OdAiException(OdAiErrorKind.AccessDenied, "ChatGPT authorization could not be verified. Sign in again from the application.");
        }

        string id = "urn:uuid:" + Guid.NewGuid();
        Write(null, new JsonObject { ["host_id"] = id });
        return Task.FromResult(id);
    }, token);

    private async Task<T> UseVaultLeaseAsync<T>(string? reference, Func<Task<T>> action, CancellationToken token)
    {
        IAsyncDisposable lease = await AcquireLeaseAsync(reference, token).ConfigureAwait(false);
        try
        {
            token.ThrowIfCancellationRequested();
            return await action().ConfigureAwait(false);
        }
        finally
        {
            try { await lease.DisposeAsync().ConfigureAwait(false); }
            catch (Exception)
            {
                throw new OdAiException(OdAiErrorKind.CredentialUnavailable, "The protected ChatGPT session lock could not be released.");
            }
        }
    }

    private async ValueTask<IAsyncDisposable> AcquireLeaseAsync(string? reference, CancellationToken token)
    {
        try
        {
            return await _options.Vault.AcquireLeaseAsync(_options.ApplicationName, reference, token).ConfigureAwait(false)
                ?? throw new InvalidOperationException();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            throw new OdAiException(OdAiErrorKind.CredentialUnavailable, "The protected ChatGPT session could not be locked.");
        }
    }

    private JsonObject Read(string? reference)
    {
        try
        {
            return _options.Vault.Read(_options.ApplicationName, reference) is { } value ? JsonNode.Parse(value)!.AsObject() : new();
        }
        catch (Exception)
        {
            throw new OdAiException(OdAiErrorKind.CredentialUnavailable, "The protected ChatGPT session could not be read.");
        }
    }

    private void Write(string? reference, JsonObject record)
    {
        string serialized = record.ToJsonString();
        try
        {
            string? previous = _options.Vault.Read(_options.ApplicationName, reference);
            _options.Vault.Write(_options.ApplicationName, reference, serialized);
            try
            {
                if (_options.Vault.Read(_options.ApplicationName, reference) == serialized)
                    return;
            }
            catch (Exception)
            {
                // Restore the previous record when read-back cannot confirm the write.
            }

            if (previous is null)
                _options.Vault.Remove(_options.ApplicationName, reference);
            else
                _options.Vault.Write(_options.ApplicationName, reference, previous);
        }
        catch (Exception)
        {
            throw new OdAiException(OdAiErrorKind.CredentialUnavailable, "The protected ChatGPT session could not be saved.");
        }
        throw new OdAiException(OdAiErrorKind.CredentialUnavailable, "The protected ChatGPT session could not be verified.");
    }

    private void RemoveCredentials(string reference, JsonObject record)
    {
        _catalogues.TryRemove(reference, out _);
        ClearTokens(record);
        try
        {
            Write(reference, record);
        }
        catch (OdAiException)
        {
            try { _options.Vault.Remove(_options.ApplicationName, reference); }
            catch (Exception)
            {
                throw new OdAiException(OdAiErrorKind.CredentialUnavailable, "The protected ChatGPT session could not be cleared.");
            }
            throw;
        }
    }

    private sealed class CatalogueSlot
    {
        internal SemaphoreSlim Gate { get; } = new(1, 1);
        internal CatalogueSnapshot? Snapshot { get; set; }
    }

    private sealed record CatalogueSnapshot(byte[] TokenFingerprint, ModelCatalogue Catalogue, long FetchedAt);

    private HttpClient CreateClient() => new(_handlerFactory()) { Timeout = TimeSpan.FromSeconds(60) };

    private static ChatGptAccountStatus Status(JsonObject record) => record["access_token"] is null
        ? ChatGptAccountStatus.Disconnected
        : ChatGptOAuthProtocol.HasPlanScope((string?)record["scope"])
            ? ChatGptAccountStatus.Authorized
            : ChatGptAccountStatus.PermissionRequired;

    private static OdAiException Reconnect() => new(OdAiErrorKind.CredentialUnavailable,
        "Sign in with ChatGPT and authorize plan usage for this connection.");

    private static void ClearTokens(JsonObject record)
    {
        foreach (string field in TokenFields)
            record.Remove(field);
    }

    private static void ApplyTokens(JsonObject record, JsonObject tokens)
    {
        if ((string?)tokens["access_token"] is not { Length: > 0 } access || access.Any(c => c is < '!' or > '~') ||
            !string.Equals((string?)tokens["token_type"], "Bearer", StringComparison.OrdinalIgnoreCase) ||
            (long?)tokens["expires_in"] is not (> 0 and <= int.MaxValue))
            throw new OpenAiAccountException("Invalid OAuth token response.");

        foreach (string field in TokenFields)
        {
            if (tokens[field] is { } value)
                record[field] = value.DeepClone();
        }
        record["expires_at"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + (long)tokens["expires_in"]!;
    }

    private static void EnsureSameSubject(JsonObject record, string subject)
    {
        if ((string?)record["subject"] is { } expected && expected != subject)
            throw new OpenAiAccountException("The account identity differs from its registration.");
    }

    private static async Task<string> ValidateIdentityAsync(HttpClient http, JsonObject tokens, string clientId, string? nonce, CancellationToken token)
    {
        JsonObject keys = await ReadJsonAsync(http, "/.well-known/jwks.json", token).ConfigureAwait(false);
        return ChatGptOAuthProtocol.ValidateIdToken((string)tokens["id_token"]!, keys, clientId, nonce, DateTimeOffset.UtcNow).Subject;
    }

    private static async Task<JsonObject> ReadJsonAsync(HttpClient http, string path, CancellationToken token)
    {
        using HttpResponseMessage response = await http.GetAsync(ChatGptOAuthProtocol.Issuer + path, token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new OpenAiAccountException("The OpenAI authorization endpoint returned an error.");
        return JsonNode.Parse(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false))!.AsObject();
    }

    private static async Task<JsonObject> ExchangeAsync(HttpClient http, Dictionary<string, string> form, CancellationToken token)
    {
        using var body = new FormUrlEncodedContent(form);
        using HttpResponseMessage response = await http.PostAsync(ChatGptOAuthProtocol.Issuer + "/api/accounts/oauth/token", body, token).ConfigureAwait(false);
        if (response.IsSuccessStatusCode)
            return JsonNode.Parse(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false))!.AsObject();

        string? terminalCode = null;
        try
        {
            using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            string? code = OpenAiChatResponse.ErrorCode(json.RootElement) ?? OpenAiChatResponse.String(json.RootElement, "error");
            if (code is "invalid_grant" or "invalid_refresh_token" or "token_expired" or "refresh_token_expired" or
                "refresh_token_invalidated" or "refresh_token_reused")
                terminalCode = code;
        }
        catch (JsonException) { }
        throw new OpenAiAccountException("The ChatGPT authorization exchange was rejected.", terminalCode);
    }
}
