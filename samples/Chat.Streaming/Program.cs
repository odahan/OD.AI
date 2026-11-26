using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Chat.Streaming <model>");
    return 2;
}

using var chat = await OdAi.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, model));
await foreach (var update in chat.GetStreamingResponseAsync("Describe sunrise in two sentences."))
    Console.Write(update.Text);

Console.WriteLine();
return 0;
