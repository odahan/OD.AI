using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var endpoint, var model])
{
    Console.Error.WriteLine("Usage: Chat.Compatible <v1-url> <model>");
    return 2;
}

var target = new ChatTarget(ChatProvider.OpenAiCompatible, model) { Endpoint = new Uri(endpoint) };
using var chat = await OdAi.CreateChatClientAsync(target);
Console.WriteLine((await chat.GetResponseAsync("Reply with the single word PONG.")).Text);
return 0;
