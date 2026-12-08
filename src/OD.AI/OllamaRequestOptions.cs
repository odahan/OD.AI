using Microsoft.Extensions.AI;
using OllamaSharp.Models;
using OllamaSharp.Models.Chat;

namespace OD.AI;

/// <summary>Maps the supported standard options into one native Ollama request.</summary>
internal static class OllamaRequestOptions
{
    internal const string ThinkingKey = "ollama.think";
    internal const string ContextKey = "ollama.num_ctx";

    internal static ChatRequest Create(ResolvedTarget target, IEnumerable<ChatMessage> messages, ChatOptions? options, bool stream)
    {
        Validate(options, target.Model);
        var defaults = target.Defaults;
        string? instructions = options?.Instructions ?? defaults?.Instructions;
        List<Message> mapped = [];
        if (!string.IsNullOrEmpty(instructions))
            mapped.Add(new Message("system", instructions));

        foreach (ChatMessage message in messages)
        {
            if ((message.Role != Microsoft.Extensions.AI.ChatRole.User &&
                 message.Role != Microsoft.Extensions.AI.ChatRole.Assistant &&
                 message.Role != Microsoft.Extensions.AI.ChatRole.System) ||
                message.Contents.Any(content => content is not TextContent))
                throw InvalidOptions("Ollama chat in this package accepts text system, user, and assistant messages.");

            mapped.Add(new Message(message.Role.Value, message.Text));
        }

        var providerOptions = new RequestOptions
        {
            Temperature = options?.Temperature ?? defaults?.Temperature,
            TopP = options?.TopP ?? defaults?.TopP,
            TopK = options?.TopK ?? defaults?.TopK,
            NumPredict = options?.MaxOutputTokens ?? defaults?.MaxOutputTokens,
            NumCtx = ReadContext(options) ?? ReadContext(defaults),
            Stop = (options?.StopSequences ?? defaults?.StopSequences)?.ToArray()
        };
        bool hasOptions = providerOptions.Temperature.HasValue || providerOptions.TopP.HasValue ||
            providerOptions.TopK.HasValue || providerOptions.NumPredict.HasValue || providerOptions.NumCtx.HasValue ||
            providerOptions.Stop is not null;
        ThinkValue? thinking = ReadThinking(options) ?? ReadThinking(defaults);

        return new ChatRequest
        {
            Model = target.Model,
            Messages = mapped,
            Stream = stream,
            Options = hasOptions ? providerOptions : null,
            Think = thinking ?? default
        };
    }

    internal static void Validate(ChatOptions? options, string model)
    {
        if (options is null)
            return;

        if (options.ModelId is not null && !string.Equals(options.ModelId, model, StringComparison.Ordinal))
            throw InvalidOptions("Acquire a new client to use a different model.");

        if (options.Tools is { Count: > 0 } || options.ToolMode is not null ||
            options.AllowMultipleToolCalls == true || options.ResponseFormat is ChatResponseFormatJson ||
            options.ConversationId is not null || options.ContinuationToken is not null ||
            options.AllowBackgroundResponses == true || options.RawRepresentationFactory is not null ||
            options.Reasoning is not null || options.Seed is not null ||
            options.FrequencyPenalty is not null || options.PresencePenalty is not null)
            throw InvalidOptions("The requested chat feature is not supported by this Ollama adapter.");

        if (options.Temperature is float temperature && (!float.IsFinite(temperature) || temperature < 0) ||
            options.TopP is float topP && (!float.IsFinite(topP) || topP is < 0 or > 1) ||
            options.TopK is < 0 || options.MaxOutputTokens is <= 0 ||
            options.StopSequences?.Any(string.IsNullOrEmpty) is true)
            throw InvalidOptions("A chat option is outside the supported range.");

        _ = ReadThinking(options);
        _ = ReadContext(options);
    }

    private static ThinkValue? ReadThinking(ChatOptions? options)
    {
        if (options?.AdditionalProperties?.TryGetValue(ThinkingKey, out object? value) != true)
            return null;

        return value switch
        {
            bool enabled => new ThinkValue(enabled),
            "low" or "medium" or "high" => new ThinkValue((string)value),
            _ => throw InvalidOptions("The Ollama thinking option requires a Boolean or low, medium, or high.")
        };
    }

    private static int? ReadContext(ChatOptions? options)
    {
        if (options?.AdditionalProperties?.TryGetValue(ContextKey, out object? value) != true)
            return null;

        return value is int size && size > 0
            ? size
            : throw InvalidOptions("The Ollama context size requires a positive integer.");
    }

    private static OdAiException InvalidOptions(string message) =>
        new(OdAiErrorKind.InvalidConfiguration, message);
}

