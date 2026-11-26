using OD.AI;

if (args is not [var endpoint])
{
    Console.Error.WriteLine("Usage: Chat.Connection <v1-url>");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
var target = new ChatTarget(ChatProvider.OpenAiCompatible, "connection-check") { Endpoint = new Uri(endpoint) };
bool reachable = await ai.TestConnectionAsync(target);
Console.WriteLine(reachable ? "Reachable" : "Unreachable");
return reachable ? 0 : 1;
