using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Chat.SessionStatistics <model>");
    return 2;
}

using var chat = await OdAi.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, model));
await chat.GetResponseAsync("Reply with the single word PONG.");
ChatSessionSnapshot snapshot = chat.GetService<ChatSessionStatistics>()!.GetSnapshot();
Console.WriteLine($"Ended calls: {snapshot.EndedCalls}, input token coverage: {snapshot.InputTokens.CallsWithUsage}");
return 0;
