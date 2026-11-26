using OD.AI;

await using var ai = await OdAi.OpenAsync();
var target = new ChatTarget(ChatProvider.OpenAiCompatible, "example")
{
    Endpoint = new Uri("http://127.0.0.1:1234/v1/")
};
var capabilities = await ai.GetChatCapabilitiesAsync(target);
Console.WriteLine($"Structured output: {capabilities.StructuredOutput}");
Console.WriteLine($"Tool calling: {capabilities.ToolCalling}");
