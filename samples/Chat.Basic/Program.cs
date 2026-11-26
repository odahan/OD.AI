using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Chat.Basic <model>");
    return 2;
}

using var chat = await OdAi.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, model));
Console.WriteLine((await chat.GetResponseAsync("Why is the sky blue? Answer in one sentence.")).Text);
return 0;
