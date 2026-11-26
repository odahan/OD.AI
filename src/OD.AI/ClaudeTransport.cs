using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;
using static OD.AI.OpenAiChatResponse;

namespace OD.AI;

/// <summary>Sends only native Claude Messages and Models requests at the resolved official endpoint.</summary>
internal sealed class ClaudeTransport(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
    OdAiCredentialResolver resolver) : IProviderTransport
{
    internal const string ApiVersion = "2026-10-21";
    private readonly HttpClient _http = new(handlerFactory()) { Timeout = Timeout.InfiniteTimeSpan };

    /// <inheritdoc />
    public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken)
    {
        string key = await ResolveKeyAsync(cancellationToken).ConfigureAwait(false);
        using var request = CreateRequest(HttpMethod.Get, "v1/models?limit=1", key);
        using HttpResponseMessage response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public async Task<ModelCatalogue> GetModelCatalogueAsync(CancellationToken cancellationToken)
    {
        string key = await ResolveKeyAsync(cancellationToken).ConfigureAwait(false);
        var models = new List<string>();
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        string? cursor = null;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            string suffix = cursor is null ? "" : "?after_id=" + Uri.EscapeDataString(cursor);
            using var request = CreateRequest(HttpMethod.Get, "v1/models" + suffix, key);
            using HttpResponseMessage response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            using JsonDocument page = await ProviderHttpClient.ReadJsonAsync(response, cancellationToken).ConfigureAwait(false);
            cursor = ReadPage(page.RootElement, models, names, seen, cancellationToken);
        } while (cursor is not null);

        return new ModelCatalogue(ModelCatalogueStatus.Available, models.AsReadOnly())
        {
            DisplayNames = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(names)
        };
    }

    private static string? ReadPage(JsonElement page, List<string> models, Dictionary<string, string> names,
        HashSet<string> seen, CancellationToken token)
    {
        if (!TryProperty(page, "data", out JsonElement data) || data.ValueKind != JsonValueKind.Array ||
            !TryProperty(page, "has_more", out JsonElement hasMore) ||
            hasMore.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw ClaudeResponse.Invalid();

        string? last = null;
        foreach (JsonElement model in data.EnumerateArray())
        {
            token.ThrowIfCancellationRequested();
            last = String(model, "id");
            if (string.IsNullOrWhiteSpace(last) || !seen.Add(last))
                throw ClaudeResponse.Invalid();
            models.Add(last);
            if (String(model, "display_name") is { Length: > 0 } name)
                names.Add(last, name);
        }

        if (!hasMore.GetBoolean())
            return null;
        return last is not null && String(page, "last_id") == last ? last : throw ClaudeResponse.Invalid();
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ProviderUpdate> ReadChatAsync(IEnumerable<ChatMessage> messages, ChatOptions? options,
        bool stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ClaudeRequest mapped = ClaudeRequest.Create(target, messages, options, stream, cancellationToken);
        using var content = mapped.Content;
        string key = await ResolveKeyAsync(cancellationToken).ConfigureAwait(false);
        using var request = CreateRequest(HttpMethod.Post, "v1/messages", key);
        request.Content = content;
        if (stream)
            request.Headers.Accept.ParseAdd("text/event-stream");
        using HttpResponseMessage response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!stream)
        {
            await using Stream jsonBody = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using JsonDocument json = await JsonDocument.ParseAsync(jsonBody,
                new JsonDocumentOptions { AllowDuplicateProperties = false }, cancellationToken).ConfigureAwait(false);
            yield return new(ClaudeResponse.Read(json.RootElement, mapped.Schema, mapped.ToolNames, cancellationToken), true);
            yield break;
        }

        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
            throw ClaudeResponse.Invalid();
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await foreach (ProviderUpdate update in ClaudeResponse.ReadStreamAsync(body, cancellationToken).ConfigureAwait(false))
            yield return update;
    }

    /// <inheritdoc />
    public void Dispose() => _http.Dispose();

    private ValueTask<string> ResolveKeyAsync(CancellationToken token) =>
        ApiKeyResolution.ResolveAsync(resolver, target.CredentialReference!, token);

    private HttpRequestMessage CreateRequest(HttpMethod method, string path, string key)
    {
        var request = new HttpRequestMessage(method, new Uri(target.Endpoint, path));
        request.Headers.Add("anthropic-version", ApiVersion);
        request.Headers.Add("x-api-key", key);
        return request;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        if (response.IsSuccessStatusCode)
            return response;

        using (response)
        {
            string? errorType = null;
            try
            {
                using JsonDocument error = await ProviderHttpClient.ReadJsonAsync(response, token).ConfigureAwait(false);
                errorType = ErrorCode(error.RootElement);
            }
            catch (JsonException)
            {
                // Fall back to HTTP status when the endpoint returns a non-JSON error.
            }
            throw Classify(errorType, response.StatusCode);
        }
    }

    internal static OdAiException Classify(string? type, HttpStatusCode? status = null) =>
        status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden || type is "authentication_error" or "permission_error"
            ? new(OdAiErrorKind.AccessDenied, "Anthropic denied API access.", status)
            : (status, type) switch
            {
                (HttpStatusCode.NotFound, _) or (_, "not_found_error") =>
                    new(OdAiErrorKind.ModelNotFound, "Anthropic could not find the requested model or resource.", status),
                (HttpStatusCode.TooManyRequests, _) or (_, "rate_limit_error") =>
                    new(OdAiErrorKind.RateLimited, "Anthropic throttled the request.", status),
                (HttpStatusCode.PaymentRequired, _) or (_, "billing_error") =>
                    new(OdAiErrorKind.QuotaExceeded, "Anthropic API credits are unavailable.", status),
                _ => new(OdAiErrorKind.ProviderFailure, "Anthropic returned an unsuccessful response.", status)
            };
}
