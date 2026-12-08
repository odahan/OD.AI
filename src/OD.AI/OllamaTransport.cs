using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.AI;
using OllamaSharp.Models.Chat;

namespace OD.AI;

/// <summary>Owns the HTTP connection and uses OllamaSharp's native chat protocol types.</summary>
internal sealed class OllamaTransport(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory) : IProviderTransport
{
    private static readonly JsonSerializerOptions OutgoingJson = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                info =>
                {
                    if (info.Type == typeof(ChatRequest))
                    {
                        JsonPropertyInfo think = info.Properties.Single(property => property.Name == "think");
                        think.ShouldSerialize = (_, value) => value is ThinkValue option && !option.Equals(default(ThinkValue));
                    }
                }
            }
        }
    };

    private static readonly JsonSerializerOptions DoneResponseJson = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                info =>
                {
                    if (info.Type != typeof(ChatDoneResponseStream))
                        return;

                    foreach (JsonPropertyInfo property in info.Properties)
                    {
                        if (property.Name is "prompt_eval_count" or "eval_count")
                            property.CustomConverter = new RawTokenCountConverter();
                    }
                }
            }
        }
    };

    private readonly HttpClient _http = new(handlerFactory())
    {
        BaseAddress = target.Endpoint,
        Timeout = Timeout.InfiniteTimeSpan
    };


    public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Get, "", null, cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task<ModelCatalogue> GetModelCatalogueAsync(CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Get, "api/tags", null, cancellationToken).ConfigureAwait(false);
        try
        {
            var root = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false);
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("models", out var models) ||
                models.ValueKind != JsonValueKind.Array)
                throw InvalidResponse();

            var names = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var model in models.EnumerateArray())
            {
                if (model.ValueKind != JsonValueKind.Object)
                    throw InvalidResponse();

                string? name = ReadString(model, "name") ?? ReadString(model, "model");
                if (string.IsNullOrWhiteSpace(name))
                    throw InvalidResponse();

                names.Add(name);
            }
            return new ModelCatalogue(ModelCatalogueStatus.Available, names.ToArray());
        }
        catch (JsonException)
        {
            throw InvalidResponse();
        }
        catch (IOException)
        {
            throw TransportError();
        }
        catch (HttpRequestException)
        {
            throw TransportError();
        }
    }

    public async IAsyncEnumerable<ProviderUpdate> ReadChatAsync(IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages,
        ChatOptions? options, bool stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ChatRequest request = OllamaRequestOptions.Create(target, messages, options, stream);
        string responseId = Guid.NewGuid().ToString("N");
        await foreach (OllamaChunk chunk in ChatAsync(request, cancellationToken).ConfigureAwait(false))
            yield return new ProviderUpdate(MapUpdate(chunk, responseId, target.Model), chunk.Response.Done);
    }

    private async IAsyncEnumerable<OllamaChunk> ChatAsync(ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(request, options: OutgoingJson);
        using HttpResponseMessage response =
            await SendAsync(HttpMethod.Post, "api/chat", content, cancellationToken).ConfigureAwait(false);
        if (!request.Stream)
        {
            yield return Parse(await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false));
            yield break;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var reader = new StreamReader(stream);
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            using var json = JsonDocument.Parse(line);
            OllamaChunk chunk = Parse(json.RootElement);
            yield return chunk;
            if (chunk.Response.Done)
                yield break;
        }
    }

    /// <inheritdoc />
    public void Dispose() => _http.Dispose();

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, HttpContent? content, CancellationToken token)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            throw TransportError();
        }

        if (response.IsSuccessStatusCode)
            return response;

        var code = response.StatusCode;
        response.Dispose();
        throw code switch
        {
            HttpStatusCode.NotFound when method == HttpMethod.Post =>
                new OdAiException(OdAiErrorKind.ModelNotFound, "The requested Ollama model was not found.", code),
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                new OdAiException(OdAiErrorKind.AccessDenied, "Ollama denied this operation.", code),
            _ => new OdAiException(OdAiErrorKind.ProviderFailure, "Ollama returned an unsuccessful HTTP status.", code)
        };
    }

    private static OllamaChunk Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw InvalidResponse();

        if (root.TryGetProperty("error", out _))
            throw new OdAiException(OdAiErrorKind.ProviderFailure, "Ollama reported a chat error.");

        if (!root.TryGetProperty("done", out var done) ||
            done.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw InvalidResponse();

        ChatResponseStream response = (done.GetBoolean()
            ? root.Deserialize<ChatDoneResponseStream>(DoneResponseJson)
            : root.Deserialize<ChatResponseStream>()) ?? throw InvalidResponse();
        long? inputTokens = ReadCount(root, "prompt_eval_count");
        long? outputTokens = ReadCount(root, "eval_count");
        OllamaGenerationMetrics? metrics = null;
        if (response.Done)
        {
            TimeSpan? total = ReadDuration(root, "total_duration");
            TimeSpan? load = ReadDuration(root, "load_duration");
            TimeSpan? prompt = ReadDuration(root, "prompt_eval_duration");
            TimeSpan? generation = ReadDuration(root, "eval_duration");
            if (total.HasValue || load.HasValue || prompt.HasValue || generation.HasValue ||
                inputTokens.HasValue || outputTokens.HasValue)
                metrics = new(total, load, prompt, generation, inputTokens, outputTokens);
        }

        return new OllamaChunk(response, inputTokens, outputTokens, metrics);
    }

    private static ChatResponseUpdate MapUpdate(OllamaChunk received, string responseId, string model)
    {
        ChatResponseStream chunk = received.Response;
        var update = new ChatResponseUpdate
        {
            ResponseId = responseId,
            RawRepresentation = chunk,
            Role = Microsoft.Extensions.AI.ChatRole.Assistant,
            ModelId = string.IsNullOrEmpty(chunk.Model) ? model : chunk.Model
        };

        if (chunk.Message?.Thinking is { Length: > 0 } thinking)
            update.Contents.Add(new TextReasoningContent(thinking));

        if (chunk.Message?.Content is { Length: > 0 } text)
            update.Contents.Add(new TextContent(text));

        if (chunk is ChatDoneResponseStream done)
        {
            update.FinishReason = done.DoneReason switch
            {
                "stop" => ChatFinishReason.Stop,
                "length" => ChatFinishReason.Length,
                _ => null
            };
        }

        if (received.InputTokens is not null || received.OutputTokens is not null)
        {
            update.Contents.Add(new UsageContent(new UsageDetails
            {
                InputTokenCount = received.InputTokens,
                OutputTokenCount = received.OutputTokens,
                TotalTokenCount = received.InputTokens is long input && received.OutputTokens is long output &&
                    input <= long.MaxValue - output ? input + output : null
            }));
        }

        if (received.Metrics is { } metrics)
            update.AdditionalProperties = new() { [OllamaGenerationMetrics.PropertyName] = metrics };

        return update;
    }

    private static TimeSpan? ReadDuration(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt64(out long nanoseconds) && nanoseconds >= 0
            ? TimeSpan.FromTicks(nanoseconds / TimeSpan.NanosecondsPerTick)
            : null;

    private static long? ReadCount(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt64(out long count) && count >= 0 ? count : null;

    private static string? ReadString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static OdAiException InvalidResponse() =>
        new(OdAiErrorKind.InvalidResponse, "Ollama returned an invalid response.");

    private static OdAiException TransportError() =>
        new(OdAiErrorKind.Transport, "The Ollama server could not be reached or the connection failed.");

    /// <summary>Keeps the SDK's raw integer fields usable while OD.AI reads the full counts separately.</summary>
    private sealed class RawTokenCountConverter : JsonConverter<int>
    {
        public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt64(out long count))
                throw new JsonException();
            return count is >= int.MinValue and <= int.MaxValue ? (int)count : 0;
        }

        public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) =>
            writer.WriteNumberValue(value);
    }
}


/// <summary>Preserves the difference between absent usage metrics and explicit zeros.</summary>
internal sealed record OllamaChunk(ChatResponseStream Response, long? InputTokens, long? OutputTokens, OllamaGenerationMetrics? Metrics);
