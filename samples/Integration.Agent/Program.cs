using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Integration.Agent <model>");
    return 2;
}

using var chat = await OdAi.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, model));
var agent = new ChatClientAgent(chat, instructions: "Answer in one sentence.");
Console.WriteLine((await agent.RunAsync("What is a comet?")).Text);
return 0;
