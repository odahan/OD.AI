using System.Text.Json;
using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Validates the correspondence between returned vectors and input positions.</summary>
internal static class EmbeddingResponse
{
    internal static GeneratedEmbeddings<Embedding<float>> Read(JsonElement root, ResolvedTarget target,
        int inputCount, int? dimensions, CancellationToken token)
    {
        bool ollama = target.Provider == ChatProvider.Ollama;
        if (root.ValueKind != JsonValueKind.Object || root.TryGetProperty("error", out _) ||
            !root.TryGetProperty(ollama ? "embeddings" : "data", out var rows) ||
            rows.ValueKind != JsonValueKind.Array || rows.GetArrayLength() != inputCount)
            throw Invalid();

        string? model = OpenAiChatResponse.String(root, "model");
        if (string.IsNullOrWhiteSpace(model))
        {
            if (target.Provider != ChatProvider.OpenAiCompatible)
                throw Invalid();

            model = target.Model;
        }

        var embeddings = new Embedding<float>[inputCount];
        int nextPosition = 0;
        foreach (JsonElement row in rows.EnumerateArray())
        {
            token.ThrowIfCancellationRequested();
            int position = nextPosition++;
            JsonElement vector = row;
            if (!ollama && (row.ValueKind != JsonValueKind.Object ||
                !row.TryGetProperty("index", out var index) || index.ValueKind != JsonValueKind.Number ||
                !index.TryGetInt32(out position) || (uint)position >= (uint)inputCount || embeddings[position] is not null ||
                !row.TryGetProperty("embedding", out vector)))
                throw Invalid();

            if (vector.ValueKind != JsonValueKind.Array || vector.GetArrayLength() == 0 ||
                dimensions is int expected && vector.GetArrayLength() != expected)
                throw Invalid();

            dimensions ??= vector.GetArrayLength();
            var coordinates = new float[vector.GetArrayLength()];
            int coordinate = 0;
            foreach (JsonElement item in vector.EnumerateArray())
            {
                token.ThrowIfCancellationRequested();
                if (item.ValueKind != JsonValueKind.Number || !item.TryGetSingle(out float value) || !float.IsFinite(value))
                    throw Invalid();

                coordinates[coordinate++] = value;
            }

            embeddings[position] = new Embedding<float>(coordinates) { ModelId = model };
        }

        var result = new GeneratedEmbeddings<Embedding<float>>(embeddings);
        var usage = ollama ? root : OpenAiChatResponse.TryProperty(root, "usage", out var usageObject) ? usageObject : default;
        long? input = Count(usage, ollama ? "prompt_eval_count" : "prompt_tokens");
        long? total = ollama ? input : Count(usage, "total_tokens");
        if (input is not null || total is not null)
            result.Usage = new UsageDetails { InputTokenCount = input, TotalTokenCount = total };

        return result;
    }

    internal static OdAiException Invalid() => new(OdAiErrorKind.InvalidResponse, "The provider returned an invalid embedding batch.");

    private static long? Count(JsonElement root, string name) =>
        OpenAiChatResponse.TryProperty(root, name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt64(out long count) && count >= 0 ? count : null;
}
