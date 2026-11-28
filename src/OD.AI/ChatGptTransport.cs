using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Uses the selected ChatGPT registration for catalogue lookup and non-persistent Responses streaming.</summary>
internal sealed class ChatGptTransport(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
    ChatGptAccountSession session) : IProviderTransport
{
    private readonly HttpClient _http = new(handlerFactory()) { Timeout = Timeout.InfiniteTimeSpan };

    /// <inheritdoc />
    public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken)
    {
        _ = await GetModelCatalogueAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public async Task<ModelCatalogue> GetModelCatalogueAsync(CancellationToken cancellationToken)
    {
        string access = await session.GetAccessTokenAsync(target.CredentialReference!, cancellationToken).ConfigureAwait(false);
        return await ReadCatalogueAsync(access, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ProviderUpdate> ReadChatAsync(IEnumerable<ChatMessage> messages, ChatOptions? options,
        bool stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        JsonObject body = BuildRequest(messages, options);
        string access = await session.GetAccessTokenAsync(target.CredentialReference!, cancellationToken).ConfigureAwait(false);
        ModelCatalogue catalogue = await ReadCatalogueAsync(access, cancellationToken).ConfigureAwait(false);
        if (!catalogue.Models.Contains(target.Model, StringComparer.Ordinal))
            throw new OdAiException(OdAiErrorKind.ModelNotFound, "The selected model is unavailable for this ChatGPT account.");

        using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "responses", access);
        request.Content = JsonContent.Create(body);
        using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, access, cancellationToken).ConfigureAwait(false);
        if (response.Content.Headers.ContentType is { MediaType: var mediaType } &&
            !string.Equals(mediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
            throw OpenAiChatResponse.Invalid();

        await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var accumulated = new StringBuilder();
        await foreach (string payload in OpenAiChatResponse.ReadEventDataAsync(responseStream, cancellationToken).ConfigureAwait(false))
        {
            if (payload == "[DONE]")
                yield break;

            using JsonDocument json = JsonDocument.Parse(payload);
            JsonElement item = json.RootElement;
            string type = OpenAiChatResponse.String(item, "type") ?? throw OpenAiChatResponse.Invalid();
            if (type.StartsWith("response.refusal.", StringComparison.Ordinal) || HasRefusal(item))
                throw new OdAiException(OdAiErrorKind.ProviderFailure, "The ChatGPT account response was refused.");

            switch (type)
            {
                case "response.failed":
                    _ = OpenAiChatResponse.TryProperty(item, "response", out JsonElement failed);
                    throw AccountError(OpenAiChatResponse.ErrorCode(failed));
                case "error":
                    throw AccountError(OpenAiChatResponse.String(item, "code") ?? OpenAiChatResponse.ErrorCode(item));
                case "response.incomplete":
                    throw new OdAiException(OdAiErrorKind.IncompleteResponse, "The ChatGPT account response was incomplete.");
                case "response.output_text.delta":
                    string delta = OpenAiChatResponse.String(item, "delta") ?? throw OpenAiChatResponse.Invalid();
                    accumulated.Append(delta);
                    if (stream && delta.Length > 0)
                        yield return new ProviderUpdate(new ChatResponseUpdate(ChatRole.Assistant, delta) { ModelId = target.Model }, false);
                    break;
                case "response.completed":
                    yield return new ProviderUpdate(ReadCompleted(item, accumulated.ToString(), stream), true);
                    yield break;
            }
        }
    }

    /// <inheritdoc />
    public void Dispose() => _http.Dispose();

    internal static void ValidateOptions(ChatOptions? options, string model)
    {
        OpenAiRequestOptions.Validate(options, model);
        if (options?.Temperature is not null || options?.TopP is not null || options?.MaxOutputTokens is not null ||
            options?.StopSequences is { Count: > 0 })
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "The requested options are unavailable with a ChatGPT account.");
    }

    private JsonObject BuildRequest(IEnumerable<ChatMessage> messages, ChatOptions? options)
    {
        ValidateOptions(options, target.Model);
        var input = new JsonArray();
        var instructions = new StringBuilder(options?.Instructions ?? target.Defaults?.Instructions);
        foreach (ChatMessage message in messages)
        {
            if (message.Contents.Any(content => content is not TextContent) ||
                message.Role.Value is not ("system" or "developer" or "user" or "assistant"))
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "This ChatGPT account adapter accepts only text messages.");

            if (message.Role.Value is "system" or "developer")
            {
                if (instructions.Length > 0)
                    instructions.AppendLine();
                instructions.Append(message.Text);
            }
            else
            {
                input.Add(new JsonObject { ["role"] = message.Role.Value, ["content"] = message.Text });
            }
        }

        if (input.Count == 0)
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Provide at least one user or assistant message.");

        var body = new JsonObject { ["model"] = target.Model, ["input"] = input, ["store"] = false, ["stream"] = true };
        if (instructions.Length > 0)
            body["instructions"] = instructions.ToString();
        return body;
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path, string access)
    {
        if (string.IsNullOrWhiteSpace(access) || access.Any(character => character is < '!' or > '~'))
            throw new OdAiException(OdAiErrorKind.CredentialUnavailable, "The ChatGPT session credential is invalid. Sign in again.");

        return new HttpRequestMessage(method, new Uri(target.Endpoint, path))
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", access) }
        };
    }

    private async Task<ModelCatalogue> ReadCatalogueAsync(string access, CancellationToken token)
    {
        using HttpRequestMessage request = CreateRequest(HttpMethod.Get, "models", access);
        using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        await EnsureSuccessAsync(response, access, token).ConfigureAwait(false);
        await using Stream stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: token).ConfigureAwait(false);
        if (!OpenAiChatResponse.TryProperty(document.RootElement, "models", out JsonElement models) || models.ValueKind != JsonValueKind.Array)
            throw OpenAiChatResponse.Invalid();

        var slugs = new List<string>();
        var labels = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonElement model in models.EnumerateArray())
        {
            if (OpenAiChatResponse.String(model, "visibility") != "list")
                continue;

            string? slug = OpenAiChatResponse.String(model, "slug");
            string? label = OpenAiChatResponse.String(model, "display_name");
            if (string.IsNullOrWhiteSpace(slug) || slug.Any(char.IsWhiteSpace) || string.IsNullOrWhiteSpace(label))
                throw OpenAiChatResponse.Invalid();
            if (labels.TryAdd(slug, label))
                slugs.Add(slug);
        }
        return new ModelCatalogue(ModelCatalogueStatus.Available, slugs.AsReadOnly())
        {
            DisplayNames = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(labels)
        };
    }

    private ChatResponseUpdate ReadCompleted(JsonElement item, string deltas, bool stream)
    {
        if (!OpenAiChatResponse.TryProperty(item, "response", out JsonElement terminal) ||
            OpenAiChatResponse.String(terminal, "status") != "completed" ||
            OpenAiChatResponse.TryProperty(terminal, "error", out JsonElement error) && error.ValueKind != JsonValueKind.Null ||
            OpenAiChatResponse.TryProperty(terminal, "incomplete_details", out JsonElement details) && details.ValueKind != JsonValueKind.Null)
            throw OpenAiChatResponse.Invalid();

        var final = new StringBuilder();
        if (OpenAiChatResponse.TryProperty(terminal, "output", out JsonElement output) && output.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement message in output.EnumerateArray())
            {
                foreach (JsonElement part in ContentParts(message))
                {
                    switch (OpenAiChatResponse.String(part, "type"))
                    {
                        case "refusal":
                            throw new OdAiException(OdAiErrorKind.ProviderFailure, "The ChatGPT account response was refused.");
                        case "output_text":
                            final.Append(OpenAiChatResponse.String(part, "text") ?? throw OpenAiChatResponse.Invalid());
                            break;
                    }
                }
            }
        }

        string complete = final.Length == 0 ? deltas : final.ToString();
        if (string.IsNullOrWhiteSpace(complete) || deltas.Length > 0 && complete != deltas)
            throw OpenAiChatResponse.Invalid();

        var update = new ChatResponseUpdate(ChatRole.Assistant, stream && deltas.Length > 0 ? null : complete)
        {
            ModelId = target.Model,
            ResponseId = OpenAiChatResponse.String(terminal, "id"),
            FinishReason = ChatFinishReason.Stop
        };
        OpenAiChatResponse.ReadUsage(terminal, update, "input_tokens", "output_tokens");
        return update;
    }

    private static bool HasRefusal(JsonElement item) =>
        OpenAiChatResponse.TryProperty(item, "part", out JsonElement part) && OpenAiChatResponse.String(part, "type") == "refusal" ||
        OpenAiChatResponse.TryProperty(item, "item", out JsonElement output) &&
        ContentParts(output).Any(content => OpenAiChatResponse.String(content, "type") == "refusal");

    private static IEnumerable<JsonElement> ContentParts(JsonElement message) =>
        OpenAiChatResponse.TryProperty(message, "content", out JsonElement content) && content.ValueKind == JsonValueKind.Array
            ? content.EnumerateArray() : [];

    private async Task EnsureSuccessAsync(HttpResponseMessage response, string access, CancellationToken token)
    {
        if (response.IsSuccessStatusCode)
            return;

        HttpStatusCode status = response.StatusCode;
        bool denied = status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;
        string? code = null;
        try
        {
            await using Stream stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: token).ConfigureAwait(false);
            code = OpenAiChatResponse.ErrorCode(document.RootElement);
        }
        catch (Exception error) when (error is JsonException || (denied && error is (IOException or HttpRequestException)))
        {
            // Admission failures may have no structured error body.
        }

        if (denied && code is not ("subscription_sharing_user_not_eligible" or "subscription_sharing_route_not_supported"
            or "subscription_sharing_usage_limit_exceeded"))
        {
            await session.InvalidateRejectedAccessTokenAsync(target.CredentialReference!, access, token).ConfigureAwait(false);
        }

        throw AccountError(code, status);
    }

    private static OdAiException AccountError(string? code, HttpStatusCode? status = null) => code switch
    {
        "subscription_sharing_usage_limit_exceeded" => new(OdAiErrorKind.QuotaExceeded,
            "The ChatGPT plan usage limit for this connection was reached.", status),
        "subscription_sharing_unsupported_capability" => new(OdAiErrorKind.InvalidConfiguration,
            "The selected ChatGPT account or model does not support this request.", status),
        _ => OpenAiChatResponse.Error(code, status)
    };
}
