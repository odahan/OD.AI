using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Converts complete responses and SSE events without treating a truncated stream as success.</summary>
internal sealed class OpenAiChatResponse(string model, JsonElement? responseSchema, IReadOnlySet<string>? toolNames)
{
    private string _responseId = Guid.NewGuid().ToString("N");
    private bool _finished;

    internal ChatResponseUpdate Read(JsonElement root, bool streaming, CancellationToken token)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw Invalid();

        if (root.TryGetProperty("error", out _))
            throw Error(ErrorCode(root));

        var update = new ChatResponseUpdate
        {
            ResponseId = _responseId = String(root, "id") ?? _responseId,
            Role = ChatRole.Assistant,
            ModelId = String(root, "model") ?? model
        };

        ReadUsage(root, update, "prompt_tokens", "completion_tokens");
        if (!TryProperty(root, "choices", out var choices) || choices.ValueKind != JsonValueKind.Array)
            throw Invalid();

        if (choices.GetArrayLength() == 0)
        {
            if (streaming && (!root.TryGetProperty("usage", out var usage) ||
                usage.ValueKind is JsonValueKind.Null or JsonValueKind.Object))
                return update;
            throw Invalid();
        }

        if (choices.GetArrayLength() != 1 || _finished)
            throw Invalid();

        JsonElement choice = choices[0];
        if (!TryProperty(choice, streaming ? "delta" : "message", out var message) ||
            message.ValueKind != JsonValueKind.Object)
            throw Invalid();

        if (TryProperty(message, "function_call", out var function) && function.ValueKind is not JsonValueKind.Null)
            throw Invalid();

        string? finish = String(choice, "finish_reason");
        if (TryProperty(message, "tool_calls", out var tools) &&
            tools.ValueKind is not (JsonValueKind.Array or JsonValueKind.Null))
            throw Invalid();

        bool hasCalls = tools.ValueKind == JsonValueKind.Array && tools.GetArrayLength() > 0;
        if (hasCalls != (finish == "tool_calls") || hasCalls && streaming)
            throw Invalid();
        if (hasCalls)
            OpenAiExtendedChat.ReadCalls(tools, toolNames, update.Contents, token);

        if (TryProperty(message, "content", out var content) && content.ValueKind is not JsonValueKind.Null)
        {
            if (content.ValueKind != JsonValueKind.String)
                throw Invalid();
            if (content.GetString() is { Length: > 0 } text)
                update.Contents.Add(new TextContent(text));
        }

        if (finish is not null)
        {
            update.FinishReason = finish switch
            {
                "stop" => ChatFinishReason.Stop,
                "length" => ChatFinishReason.Length,
                "content_filter" => ChatFinishReason.ContentFilter,
                "tool_calls" => ChatFinishReason.ToolCalls,
                _ => throw Invalid()
            };
            _finished = true;
        }
        else if (!streaming)
        {
            throw Invalid();
        }

        if (responseSchema is { } schema)
            OpenAiExtendedChat.CheckStructuredResult(schema, update, message, token);
        return update;
    }

    internal async IAsyncEnumerable<ProviderUpdate> ReadStreamAsync(Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (string data in ReadEventDataAsync(stream, cancellationToken).ConfigureAwait(false))
        {
            if (data == "[DONE]")
            {
                if (_finished)
                    yield return new ProviderUpdate(new ChatResponseUpdate { ResponseId = _responseId }, true);
                yield break;
            }

            using JsonDocument json = JsonDocument.Parse(data);
            yield return new ProviderUpdate(Read(json.RootElement, streaming: true, cancellationToken), false);
        }
    }

    internal static async IAsyncEnumerable<string> ReadEventDataAsync(Stream stream,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);
        var payload = new StringBuilder();
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                if (payload.Length > 0)
                    payload.Append('\n');
                int start = line.Length > 5 && line[5] == ' ' ? 6 : 5;
                payload.Append(line.AsSpan(start));
            }
            else if (line.Length == 0 && payload.Length > 0)
            {
                string data = payload.ToString();
                payload.Clear();
                yield return data;
            }
        }

        if (payload.Length > 0)
            yield return payload.ToString();
    }

    internal static bool ReadUsage(JsonElement root, ChatResponseUpdate update, string inputField, string outputField)
    {
        if (!TryProperty(root, "usage", out var usage) || usage.ValueKind != JsonValueKind.Object)
            return false;

        update.Contents.Add(new UsageContent(new UsageDetails
        {
            InputTokenCount = Count(usage, inputField),
            OutputTokenCount = Count(usage, outputField),
            TotalTokenCount = Count(usage, "total_tokens")
        }));
        return true;
    }

    private static long? Count(JsonElement element, string name) =>
        TryProperty(element, name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt64(out long count) && count >= 0 ? count : null;

    internal static bool TryProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
            return element.TryGetProperty(name, out value);

        value = default;
        return false;
    }

    internal static string? String(JsonElement element, string name) =>
        TryProperty(element, name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    internal static string? ErrorCode(JsonElement element) =>
        TryProperty(element, "error", out var error) ? String(error, "code") ?? String(error, "type") : null;

    internal static OdAiException Error(string? code, HttpStatusCode? status = null)
    {
        if (status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return new(OdAiErrorKind.AccessDenied, "The provider denied API access.", status);
        if (code == "model_not_found")
            return new(OdAiErrorKind.ModelNotFound, "The provider could not find the requested model.", status);
        if (code is "insufficient_quota" or "quota_exceeded")
            return new(OdAiErrorKind.QuotaExceeded, "The provider quota is exhausted.", status);
        if (status == HttpStatusCode.TooManyRequests || code == "rate_limit_exceeded")
            return new(OdAiErrorKind.RateLimited, "The provider rate limit was reached.", status);

        return new(OdAiErrorKind.ProviderFailure, "The provider returned an unsuccessful response.", status);
    }

    internal static OdAiException Invalid() =>
        new(OdAiErrorKind.InvalidResponse, "The provider returned an invalid chat or catalogue response.");
}

