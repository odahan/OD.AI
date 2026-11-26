using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var endpoint, var model])
{
    Console.Error.WriteLine("Usage: Embeddings.Compatible <endpoint> <model>");
    return 2;
}

var target = new EmbeddingTarget(ChatProvider.OpenAiCompatible, model) { Endpoint = new Uri(endpoint) };
using var generator = await OdAi.CreateEmbeddingGeneratorAsync(target);
var embeddings = await generator.GenerateAsync(["a green bicycle"]);
Console.WriteLine($"Vector dimensions: {embeddings[0].Vector.Length}");
return 0;
