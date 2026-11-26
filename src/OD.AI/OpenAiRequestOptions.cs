using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;
using System.ClientModel;

namespace OD.AI;

/// <summary>Maps chat inputs and options to the selected OpenAI wire contract.</summary>
internal static class OpenAiRequestOptions
{
    internal const string StoreKey = "openai.store";
    private static readonly JsonSerializerOptions WireJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    internal static BinaryContent Create(ResolvedTarget target, IEnumerable<ChatMessage> messages, ChatOptions? options,
        bool stream, CancellationToken token, out JsonElement? responseSchema, out IReadOnlySet<string>? toolNames)
    {
        bool advanced = OpenAiExtendedChat.Supports(target);
        Validate(options, target.Model, advanced);
        var features = OpenAiExtendedChat.Create(options, stream, token);
        responseSchema = features.Schema;
        toolNames = features.ToolNames;
        var defaults = target.Defaults;
        string? instructions = options?.Instructions ?? defaults?.Instructions;
        var mapped = new List<WireMessage>();
        long pdfBytes = 0;
        if (!string.IsNullOrEmpty(instructions))
            mapped.Add(new WireMessage("system", instructions));

        foreach (ChatMessage message in messages)
        {
            token.ThrowIfCancellationRequested();
            if (message.Role.Value is ("system" or "developer" or "user" or "assistant") &&
                message.Contents.All(content => content is TextContent))
                mapped.Add(new WireMessage(message.Role.Value, message.Text));
            else if (advanced)
                MapExtendedMessage(message, mapped, stream, ref pdfBytes, token);
            else
                throw Invalid("This provider accepts text system, developer, user, and assistant messages.");
        }

        if (mapped.Count == 0)
            throw Invalid("Provide at least one chat message.");

        int? maxTokens = options?.MaxOutputTokens ?? defaults?.MaxOutputTokens;
        bool official = target.Provider == ChatProvider.OpenAi;
        var request = new WireRequest(target.Model, mapped, stream, options?.Temperature ?? defaults?.Temperature,
            options?.TopP ?? defaults?.TopP, official ? maxTokens : null, official ? null : maxTokens,
            options?.StopSequences ?? defaults?.StopSequences, Store(options) ?? Store(defaults),
            official && stream ? new StreamSettings(IncludeUsage: true) : null,
            features.ResponseFormat, features.Tools, features.ToolChoice, features.ParallelToolCalls);
        return BinaryContent.Create(BinaryData.FromObjectAsJson(request, WireJson));
    }

    internal static void Validate(ChatOptions? options, string model, bool allowExtended = false)
    {
        if (options is null)
            return;

        if (options.ModelId is not null && !string.Equals(options.ModelId, model, StringComparison.Ordinal))
            throw Invalid("Acquire a new client to use a different model.");

        if (!allowExtended && (options.Tools is { Count: > 0 } || options.ToolMode is not null ||
            options.AllowMultipleToolCalls == true || options.ResponseFormat is ChatResponseFormatJson) ||
            options.ConversationId is not null || options.ContinuationToken is not null ||
            options.AllowBackgroundResponses == true || options.RawRepresentationFactory is not null ||
            options.Reasoning is not null || options.Seed is not null || options.TopK is not null ||
            options.FrequencyPenalty is not null || options.PresencePenalty is not null ||
            options.AdditionalProperties?.Keys.Any(key => key != StoreKey) is true)
            throw Invalid("The requested chat feature is not supported by this OpenAI adapter.");

        if (options.Temperature is float t && (!float.IsFinite(t) || t is < 0 or > 2) ||
            options.TopP is float p && (!float.IsFinite(p) || p is < 0 or > 1) ||
            options.MaxOutputTokens is <= 0 || options.StopSequences is { Count: > 4 } ||
            options.StopSequences?.Any(string.IsNullOrEmpty) is true)
            throw Invalid("A chat option is outside the supported range.");

        _ = Store(options);
    }

    private static bool? Store(ChatOptions? options)
    {
        if (options?.AdditionalProperties?.TryGetValue(StoreKey, out object? value) != true)
            return null;

        return value is false ? false : throw Invalid("The OpenAI storage option only accepts an explicit false.");
    }

    internal static OdAiException Invalid(string message) => new(OdAiErrorKind.InvalidConfiguration, message);

    private static void MapExtendedMessage(ChatMessage message, List<WireMessage> mapped, bool stream,
        ref long pdfBytes, CancellationToken token)
    {
        switch (message.Role.Value)
        {
            case "user":
                mapped.Add(new WireMessage("user", OpenAiExtendedChat.MapUserContent(message.Contents, ref pdfBytes, token)));
                break;
            case "assistant" when !stream && message.Contents.All(content => content is TextContent or FunctionCallContent):
                mapped.Add(new WireMessage("assistant", string.IsNullOrEmpty(message.Text) ? null : message.Text,
                    OpenAiExtendedChat.MapCalls(message.Contents.OfType<FunctionCallContent>())));
                break;
            case "tool" when !stream && message.Contents.Count > 0 && message.Contents.All(content => content is FunctionResultContent):
                foreach (FunctionResultContent result in message.Contents.Cast<FunctionResultContent>())
                {
                    token.ThrowIfCancellationRequested();
                    mapped.Add(new WireMessage("tool", OpenAiExtendedChat.MapToolResult(result), ToolCallId: result.CallId));
                }
                break;
            default:
                throw Invalid("The selected chat mode does not support the message role or content.");
        }
    }

    private sealed record WireMessage(string Role, object? Content, object? ToolCalls = null, string? ToolCallId = null);

    private sealed record StreamSettings(bool IncludeUsage);

    private sealed record WireRequest(string Model, List<WireMessage> Messages, bool Stream, float? Temperature,
        float? TopP, int? MaxCompletionTokens, int? MaxTokens, IList<string>? Stop, bool? Store, StreamSettings? StreamOptions,
        object? ResponseFormat, object? Tools, object? ToolChoice, bool? ParallelToolCalls);
}

