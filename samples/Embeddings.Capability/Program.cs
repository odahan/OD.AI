using OD.AI;

await using var ai = await OdAi.OpenAsync();
Console.WriteLine(await ai.GetEmbeddingCapabilityAsync(new EmbeddingTarget(ChatProvider.Ollama, "example")));
