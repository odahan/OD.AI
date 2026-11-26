using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Profiles.Memory <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
await ai.SetMemoryProfileAsync("local", new ChatTarget(ChatProvider.Ollama, model));
using var chat = await ai.CreateChatClientAsync("local");
Console.WriteLine("Client acquired from memory alias.");
return 0;
