using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Contains Ollama's server-side measurements for one completed chat response.</summary>
/// <param name="TotalDuration">Total duration reported by Ollama.</param>
/// <param name="LoadDuration">Time spent loading the model.</param>
/// <param name="PromptEvaluationDuration">Time spent evaluating the prompt.</param>
/// <param name="GenerationDuration">Time spent generating output.</param>
/// <param name="InputTokens">Number of input tokens evaluated.</param>
/// <param name="OutputTokens">Number of output tokens generated.</param>
public sealed record OllamaGenerationMetrics(TimeSpan? TotalDuration, TimeSpan? LoadDuration,
    TimeSpan? PromptEvaluationDuration, TimeSpan? GenerationDuration, long? InputTokens, long? OutputTokens)
{
    internal const string PropertyName = "od.ai.ollama.generation_metrics";

    /// <summary>Gets the metrics from a terminal streaming update, when supplied by Ollama.</summary>
    public static OllamaGenerationMetrics? From(ChatResponseUpdate update) => Read(update.AdditionalProperties);

    /// <summary>Gets the metrics associated with a complete response, when supplied by Ollama.</summary>
    public static OllamaGenerationMetrics? From(ChatResponse response) =>
        Read(response.AdditionalProperties) ??
        response.Messages.Select(message => Read(message.AdditionalProperties)).LastOrDefault(metrics => metrics is not null);

    private static OllamaGenerationMetrics? Read(AdditionalPropertiesDictionary? properties) =>
        properties?.TryGetValue(PropertyName, out object? value) == true ? value as OllamaGenerationMetrics : null;
}
