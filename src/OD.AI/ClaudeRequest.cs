using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Validates and maps the common chat contract to native Claude Messages.</summary>
internal sealed record ClaudeRequest(JsonContent Content, JsonElement? Schema, IReadOnlySet<string>? ToolNames)
{
    internal const string SonnetModel = "claude-sonnet-5-5";
    internal const string HaikuModel = "claude-haiku-5-5";
    private const int DefaultMaxTokens = 1024;
    private const int MaxImageBytes = 5_000_000;
    private static readonly JsonSerializerOptions WireJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    internal static ChatCapabilities Describe(string model)
    {
        var route = new CapabilityAssessment(CapabilityStatus.Supported, "Official Anthropic Messages and Models routes. Account access is not probed.");
        var unsupported = new CapabilityAssessment(CapabilityStatus.Unsupported, "Advanced chat in OD.AI is qualified for Claude Sonnet 5.5 and Haiku 5.5.");
        var advanced = IsQualified(model)
            ? new CapabilityAssessment(CapabilityStatus.Supported, "Qualified on Claude Messages with complete responses.")
            : unsupported;
        return new ChatCapabilities(route, route, route, advanced,
            new(CapabilityStatus.Unsupported, "Claude API version 2026-10-21 does not accept temperature."), advanced)
        {
            ImageInput = IsQualified(model) ? new(CapabilityStatus.Supported, "Inline PNG and JPEG.") : unsupported,
            DocumentInput = IsQualified(model) ? new(CapabilityStatus.Supported, "Inline PDF.") : unsupported
        };
    }

    private static bool IsQualified(string model) => model is SonnetModel or HaikuModel;

    internal static void ValidateOptions(ChatOptions? options, string model, bool allowAdvanced)
    {
        if (options is null)
            return;

        if (options.ModelId is not null && options.ModelId != model)
            throw Invalid("Acquire a new client to use a different Claude model.");
        if (!allowAdvanced && HasAdvancedOptions(options) ||
            options.Temperature is not null || options.TopP is not null || options.TopK is not null ||
            options.ConversationId is not null || options.ContinuationToken is not null ||
            options.AllowBackgroundResponses == true || options.RawRepresentationFactory is not null ||
            options.Reasoning is not null || options.Seed is not null ||
            options.FrequencyPenalty is not null || options.PresencePenalty is not null ||
            options.AdditionalProperties is { Count: > 0 })
            throw Invalid("A chat option is not supported by this Claude target.");
        if (options.MaxOutputTokens is <= 0 || options.StopSequences?.Any(string.IsNullOrEmpty) is true)
            throw Invalid("Supply positive output tokens and nonempty stop sequences when specified.");
    }

    private static bool HasAdvancedOptions(ChatOptions options) =>
        options.ResponseFormat is ChatResponseFormatJson || options.Tools is { Count: > 0 } ||
        options.ToolMode is not null || options.AllowMultipleToolCalls == true;

    internal static ClaudeRequest Create(ResolvedTarget target, IEnumerable<ChatMessage> messages,
        ChatOptions? options, bool stream, CancellationToken token)
    {
        bool advanced = IsQualified(target.Model);
        ValidateOptions(options, target.Model, advanced);
        if (stream && options is not null && HasAdvancedOptions(options))
            throw Invalid("Use a complete Claude response for a JSON schema or function exchange.");

        JsonElement? schema = null;
        OutputSettings? output = null;
        if (options?.ResponseFormat is ChatResponseFormatJson format)
        {
            if (format.Schema is not { ValueKind: JsonValueKind.Object } definition || options.Tools is { Count: > 0 } ||
                options.ToolMode is not null || options.AllowMultipleToolCalls == true)
                throw Invalid("Supply an object JSON Schema in a request separate from function tools.");
            schema = OpenAiStructuredSchema.Validate(definition, token);
            output = new(new("json_schema", schema.Value));
        }

        var toolNames = new HashSet<string>(StringComparer.Ordinal);
        List<Tool>? tools = null;
        if (options?.Tools is { Count: > 0 } declarations)
        {
            tools = new(declarations.Count);
            foreach (AITool tool in declarations)
            {
                token.ThrowIfCancellationRequested();
                if (tool is not AIFunctionDeclaration function || !IsFunctionName(function.Name) ||
                    function.JsonSchema.ValueKind != JsonValueKind.Object || !toolNames.Add(function.Name))
                    throw Invalid("Supply function declarations with unique names and object parameter schemas.");
                tools.Add(new(function.Name, function.Description, function.JsonSchema));
            }
        }

        ToolChoice? choice = options?.ToolMode switch
        {
            null when tools is null && options?.AllowMultipleToolCalls != true => null,
            null or AutoChatToolMode when tools is not null => new("auto", options?.AllowMultipleToolCalls == false ? true : null),
            NoneChatToolMode => tools is not null ? new("none") : null,
            _ => throw Invalid("Claude function declarations support automatic or disabled tool selection.")
        };

        string? instructions = options?.Instructions ?? target.Defaults?.Instructions;
        (List<Turn> turns, string? system) = MapMessages(messages, instructions, advanced, stream, token);
        int maxTokens = options?.MaxOutputTokens ?? target.Defaults?.MaxOutputTokens ?? DefaultMaxTokens;
        var body = new WireRequest(target.Model, maxTokens, turns, system, stream, tools, choice, output,
            options?.StopSequences ?? target.Defaults?.StopSequences);
        return new(JsonContent.Create(body, options: WireJson), schema,
            tools is not null && choice?.Type != "none" ? toolNames : null);
    }

    private static (List<Turn>, string?) MapMessages(IEnumerable<ChatMessage> messages, string? instructions,
        bool advanced, bool stream, CancellationToken token)
    {
        var system = new List<string>();
        if (!string.IsNullOrWhiteSpace(instructions))
            system.Add(instructions);
        var turns = new List<Turn>();
        var pendingCalls = new HashSet<string>(StringComparer.Ordinal);

        foreach (ChatMessage message in messages)
        {
            token.ThrowIfCancellationRequested();
            string role = message.Role.Value;
            if (role is "system" or "developer")
            {
                if (turns.Count > 0 || message.Contents.Any(content => content is not TextContent))
                    throw Invalid("Use text-only system or developer messages before the first conversation turn.");
                if (!string.IsNullOrWhiteSpace(message.Text))
                    system.Add(message.Text);
                continue;
            }

            var parts = new List<object>(message.Contents.Count);
            if (role == "tool" && advanced && !stream)
            {
                foreach (AIContent content in message.Contents)
                {
                    token.ThrowIfCancellationRequested();
                    if (content is not FunctionResultContent result || !pendingCalls.Remove(result.CallId))
                        throw Invalid("Provide one tool result for each matching Claude call in the preceding assistant turn.");
                    parts.Add(new { type = "tool_result", tool_use_id = result.CallId, content = OpenAiExtendedChat.MapToolResult(result) });
                }
                role = "user";
            }
            else if (role is "user" or "assistant")
            {
                if (pendingCalls.Count > 0)
                    throw Invalid("Return all pending Claude tool results before the next conversation turn.");
                foreach (AIContent content in message.Contents)
                {
                    token.ThrowIfCancellationRequested();
                    parts.Add(MapContent(content, role, advanced, stream, pendingCalls));
                }
            }
            else
                throw Invalid("The message role is not supported by this Claude request.");

            if (parts.Count == 0)
                throw Invalid("Supply at least one content block for each Claude turn.");
            if (turns.Count > 0 && turns[^1].Role == role)
                turns[^1].Content.AddRange(parts);
            else
                turns.Add(new(role, parts));
        }

        if (turns.Count == 0 || turns[0].Role != "user" || pendingCalls.Count > 0)
            throw Invalid("A Claude conversation must start with a user turn and resolve all tool calls in the supplied history.");
        return (turns, system.Count == 0 ? null : string.Join("\n\n", system));
    }

    private static object MapContent(AIContent content, string role, bool advanced, bool stream, HashSet<string> pendingCalls)
    {
        if (content is TextContent { Text.Length: > 0 } text)
            return new { type = "text", text = text.Text };
        if (advanced && role == "user" && content is DataContent data)
            return MapAttachment(data);
        if (role == "assistant" && content is TextReasoningContent { ProtectedData: { Length: > 0 } signed })
            return MapReasoning(signed);
        if (advanced && !stream && role == "assistant" && content is FunctionCallContent call &&
            !string.IsNullOrWhiteSpace(call.CallId) && IsFunctionName(call.Name) && call.Exception is null &&
            !call.InformationalOnly && pendingCalls.Add(call.CallId))
            return new { type = "tool_use", id = call.CallId, name = call.Name, input = EncodeArguments(call.Arguments) };

        throw Invalid("A message contains content that is not supported by this Claude target or mode.");
    }

    private static JsonElement MapReasoning(string signed)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(signed, new JsonDocumentOptions { AllowDuplicateProperties = false });
            if (ClaudeResponse.IsSignedReasoning(document.RootElement))
                return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            // The opaque data is specific to Claude and may have come from another provider.
        }
        throw Invalid("Supply the original protected reasoning block returned by Claude.");
    }

    private static object MapAttachment(DataContent data)
    {
        string mediaType = data.MediaType.ToLowerInvariant();
        if (mediaType is not ("image/png" or "image/jpeg" or "application/pdf"))
            throw Invalid("The Claude adapter accepts PNG, JPEG and PDF attachments.");
        ReadOnlyMemory<byte> bytes = data.Data;
        bool pdf = mediaType == "application/pdf";
        if (pdf ? !bytes.Span.StartsWith("%PDF-"u8) :
            bytes.Length > MaxImageBytes || !OpenAiExtendedChat.HasImageHeader(bytes.Span, mediaType))
            throw Invalid("The attachment does not match its declared Claude format or exceeds the image size limit.");
        return new
        {
            type = pdf ? "document" : "image",
            source = new { type = "base64", media_type = mediaType, data = Convert.ToBase64String(bytes.Span) }
        };
    }

    private static JsonElement EncodeArguments(IDictionary<string, object?>? arguments)
    {
        try
        {
            return JsonSerializer.SerializeToElement(arguments ?? new Dictionary<string, object?>());
        }
        catch (Exception error) when (error is JsonException or NotSupportedException or ArgumentException)
        {
            throw Invalid("Claude function arguments must be JSON serializable.");
        }
    }

    private static bool IsFunctionName(string name) => name.Length is >= 1 and <= 64 &&
        name.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');

    private static OdAiException Invalid(string message) => new(OdAiErrorKind.InvalidConfiguration, message);

    private sealed record WireRequest(string Model, int MaxTokens, List<Turn> Messages, string? System, bool Stream,
        List<Tool>? Tools, ToolChoice? ToolChoice, OutputSettings? OutputConfig, IList<string>? StopSequences);
    private sealed record Turn(string Role, List<object> Content);
    private sealed record Tool(string Name, string Description, JsonElement InputSchema);
    private sealed record ToolChoice(string Type, bool? DisableParallelToolUse = null);
    private sealed record OutputSettings(OutputFormat Format);
    private sealed record OutputFormat(string Type, JsonElement Schema);
}
