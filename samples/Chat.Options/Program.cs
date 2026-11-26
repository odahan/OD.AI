using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Chat.Options <model>");
    return 2;
}

using var chat = await OdAi.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, model));
var options = new ChatOptions { Instructions = "Answer in English.", Temperature = 0, MaxOutputTokens = 128 };
Console.WriteLine((await chat.GetResponseAsync("Name three planets.", options)).Text);
return 0;
