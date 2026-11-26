using OD.AI;

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    EventSink = (item, _) =>
    {
        Console.WriteLine($"{item.Operation}: {item.Stage}");
        return ValueTask.CompletedTask;
    }
});
await ai.ValidateTargetAsync(new ChatTarget(ChatProvider.Ollama, "example"));
