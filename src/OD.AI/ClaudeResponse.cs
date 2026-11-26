using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;
using static OD.AI.OpenAiChatResponse;

namespace OD.AI;

/// <summary>Translates Claude response blocks and incremental events to Microsoft.Extensions.AI.</summary>
internal sealed class ClaudeResponse
{
    private string _id = "";
    private string _model = "";
    private bool _started;
    private int _nextIndex;
    private string? _openBlock;
    private ChatFinishReason? _finish;
    private long? _input;
    private long? _cacheCreated;
    private long? _cacheRead;
    private long? _output;

    internal static ChatResponseUpdate Read(JsonElement message, JsonElement? schema,
        IReadOnlySet<string>? toolNames, CancellationToken token)
    {
        ThrowIfError(message);
        var reader = new ClaudeResponse();
        JsonElement blocks = reader.Start(message);
        string? stop = String(message, "stop_reason");
        reader._finish = FinishReason(stop);
        var update = reader.Update();
        var calls = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement block in blocks.EnumerateArray())
        {
            token.ThrowIfCancellationRequested();
            switch (String(block, "type"))
            {
                case "text":
                    AddText(block, update);
                    break;
                case "tool_use":
                    update.Contents.Add(ReadCall(block, toolNames, calls));
                    break;
                case "thinking" or "redacted_thinking":
                    if (!IsSignedReasoning(block))
                        throw Invalid();
                    update.Contents.Add(new TextReasoningContent("") { ProtectedData = block.GetRawText() });
                    break;
                default:
                    throw Invalid();
            }
        }
        if ((calls.Count != 0) != (reader._finish == ChatFinishReason.ToolCalls))
            throw Invalid();
        if (schema is { } definition)
        {
            if (stop != "end_turn" || string.IsNullOrWhiteSpace(update.Text))
                throw new OdAiException(OdAiErrorKind.InvalidResponse, "Anthropic did not complete a structured response.");
            OpenAiStructuredSchema.ValidateResult(definition, update.Text, token);
        }
        reader.AddUsage(update);
        return update;
    }

    internal static async IAsyncEnumerable<ProviderUpdate> ReadStreamAsync(Stream body,
        [EnumeratorCancellation] CancellationToken token)
    {
        var reader = new ClaudeResponse();
        await foreach (string payload in ReadEventDataAsync(body, token).ConfigureAwait(false))
        {
            token.ThrowIfCancellationRequested();
            using JsonDocument json = JsonDocument.Parse(payload, new JsonDocumentOptions { AllowDuplicateProperties = false });
            if (reader.ReadEvent(json.RootElement) is { } update)
            {
                yield return update;
                if (update.IsTerminal)
                    yield break;
            }
        }
    }

    private ProviderUpdate? ReadEvent(JsonElement frame)
    {
        ThrowIfError(frame);
        switch (String(frame, "type") ?? throw Invalid())
        {
            case "message_start":
                if (_started || !TryProperty(frame, "message", out JsonElement message) || Start(message).GetArrayLength() != 0)
                    throw Invalid();
                _started = true;
                return null;
            case "content_block_start":
                return StartBlock(frame);
            case "content_block_delta":
                return ReadBlockDelta(frame);
            case "content_block_stop":
                RequireOpenBlock(frame);
                _openBlock = null;
                _nextIndex++;
                return null;
            case "message_delta":
                if (!_started || _openBlock is not null || !TryProperty(frame, "delta", out JsonElement delta) ||
                    delta.ValueKind != JsonValueKind.Object)
                    throw Invalid();
                if (String(delta, "stop_reason") is { } stop)
                {
                    if (_finish is not null)
                        throw Invalid();
                    _finish = FinishReason(stop);
                    if (_finish == ChatFinishReason.ToolCalls)
                        throw Invalid();
                }
                ReadUsage(frame);
                return null;
            case "message_stop":
                if (!_started || _openBlock is not null || _finish is null)
                    throw Invalid();
                ChatResponseUpdate terminal = Update();
                AddUsage(terminal);
                return new(terminal, true);
            default:
                return null;
        }
    }

    private JsonElement Start(JsonElement message)
    {
        if (String(message, "type") != "message" || String(message, "role") != "assistant" ||
            String(message, "id") is not { Length: > 0 } id || String(message, "model") is not { Length: > 0 } model ||
            !TryProperty(message, "content", out JsonElement content) || content.ValueKind != JsonValueKind.Array)
            throw Invalid();
        _id = id;
        _model = model;
        ReadUsage(message);
        return content;
    }

    private ProviderUpdate? StartBlock(JsonElement frame)
    {
        if (!_started || _finish is not null || _openBlock is not null || BlockIndex(frame) != _nextIndex ||
            !TryProperty(frame, "content_block", out JsonElement block))
            throw Invalid();
        _openBlock = String(block, "type") switch
        {
            "text" => "text",
            "thinking" or "redacted_thinking" => "thinking",
            _ => throw Invalid()
        };
        if (_openBlock != "text")
            return null;

        ChatResponseUpdate update = Update();
        AddText(block, update);
        return update.Contents.Count > 0 ? new(update, false) : null;
    }

    private ProviderUpdate? ReadBlockDelta(JsonElement frame)
    {
        RequireOpenBlock(frame);
        if (!TryProperty(frame, "delta", out JsonElement delta))
            throw Invalid();
        string? type = String(delta, "type");
        if (_openBlock == "thinking" && type is ("thinking_delta" or "signature_delta"))
            return null;
        if (_openBlock != "text" || type != "text_delta")
            throw Invalid();

        ChatResponseUpdate update = Update();
        AddText(delta, update);
        return update.Contents.Count > 0 ? new(update, false) : null;
    }

    private void RequireOpenBlock(JsonElement frame)
    {
        if (!_started || _openBlock is null || BlockIndex(frame) != _nextIndex)
            throw Invalid();
    }

    private static int BlockIndex(JsonElement value) =>
        TryProperty(value, "index", out JsonElement index) && index.ValueKind == JsonValueKind.Number &&
        index.TryGetInt32(out int parsed) && parsed >= 0 ? parsed : throw Invalid();

    private static void AddText(JsonElement block, ChatResponseUpdate update)
    {
        string text = String(block, "text") ?? throw Invalid();
        if (text.Length > 0)
            update.Contents.Add(new TextContent(text));
    }

    private static FunctionCallContent ReadCall(JsonElement block, IReadOnlySet<string>? names, HashSet<string> ids)
    {
        string? id = String(block, "id");
        if (string.IsNullOrWhiteSpace(id) || !ids.Add(id) || names is null ||
            String(block, "name") is not { } name || !names.Contains(name) ||
            !TryProperty(block, "input", out JsonElement input) || input.ValueKind != JsonValueKind.Object)
            throw Invalid();
        var arguments = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (JsonProperty property in input.EnumerateObject())
        {
            if (!arguments.TryAdd(property.Name, property.Value.Clone()))
                throw Invalid();
        }
        return new(id, name, arguments);
    }

    internal static bool IsSignedReasoning(JsonElement block) => String(block, "type") switch
    {
        "thinking" => String(block, "thinking") is not null && String(block, "signature") is { Length: > 0 },
        "redacted_thinking" => String(block, "data") is { Length: > 0 },
        _ => false
    };

    private static ChatFinishReason FinishReason(string? reason) => reason switch
    {
        "end_turn" or "stop_sequence" => ChatFinishReason.Stop,
        "max_tokens" or "model_context_window_exceeded" => ChatFinishReason.Length,
        "tool_use" => ChatFinishReason.ToolCalls,
        "refusal" => throw new OdAiException(OdAiErrorKind.ProviderFailure, "Claude refused the response."),
        "pause_turn" => throw new OdAiException(OdAiErrorKind.IncompleteResponse, "Claude paused the response."),
        _ => throw Invalid()
    };

    private void ReadUsage(JsonElement source)
    {
        if (!TryProperty(source, "usage", out JsonElement usage))
            return;
        _input = Count(usage, "input_tokens") ?? _input;
        _cacheCreated = Count(usage, "cache_creation_input_tokens") ?? _cacheCreated;
        _cacheRead = Count(usage, "cache_read_input_tokens") ?? _cacheRead;
        _output = Count(usage, "output_tokens") ?? _output;
    }

    private static long? Count(JsonElement usage, string name) =>
        TryProperty(usage, name, out JsonElement count) && count.ValueKind == JsonValueKind.Number &&
        count.TryGetInt32(out int value) && value >= 0 ? value : null;

    private void AddUsage(ChatResponseUpdate update)
    {
        long? input = _input is long count ? count + (_cacheCreated ?? 0) + (_cacheRead ?? 0) : null;
        if (input is not null || _output is not null)
            update.Contents.Add(new UsageContent(new UsageDetails
            {
                InputTokenCount = input,
                OutputTokenCount = _output,
                TotalTokenCount = input + _output
            }));
    }

    private ChatResponseUpdate Update() => new()
    {
        ResponseId = _id, ModelId = _model, Role = ChatRole.Assistant, FinishReason = _finish
    };

    private static void ThrowIfError(JsonElement value)
    {
        if (String(value, "type") == "error")
            throw ClaudeTransport.Classify(ErrorCode(value));
    }

    internal static OdAiException Invalid() =>
        new(OdAiErrorKind.InvalidResponse, "Anthropic returned an invalid Messages or Models response.");
}
