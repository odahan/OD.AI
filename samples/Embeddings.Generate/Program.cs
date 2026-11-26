using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Embeddings.Generate <model>");
    return 2;
}

using var generator = await OdAi.CreateEmbeddingGeneratorAsync(new EmbeddingTarget(ChatProvider.Ollama, model));
var embeddings = await generator.GenerateAsync(["a green bicycle"]);
Console.WriteLine($"Vector dimensions: {embeddings[0].Vector.Length}");
return 0;
