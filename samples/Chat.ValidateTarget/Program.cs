using OD.AI;

if (args is not [var endpoint, var model])
{
    Console.Error.WriteLine("Usage: Chat.ValidateTarget <v1-url> <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
await ai.ValidateTargetAsync(new ChatTarget(ChatProvider.OpenAiCompatible, model) { Endpoint = new Uri(endpoint) });
Console.WriteLine("Target configuration accepted.");
return 0;
