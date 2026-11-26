using System.Text.Json;
using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Chat.ToolResult <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = (reference, _) => ValueTask.FromResult<OdAiCredential?>(
        reference == "openai" && Environment.GetEnvironmentVariable("OPENAI_API_KEY") is { } key
            ? new OdAiCredential(OdAiCredentialKind.ApiKey, key) : null)
});
var target = new ChatTarget(ChatProvider.OpenAi, model)
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "openai"
};
using var chat = await ai.CreateChatClientAsync(target);
var lookup = AIFunctionFactory.CreateDeclaration("lookup_weather", "Look up the weather in the named city.",
    JsonSerializer.Deserialize<JsonElement>("""{"type":"object","properties":{"city":{"type":"string"}},"required":["city"]}"""));
var options = new ChatOptions { Tools = [lookup], ToolMode = ChatToolMode.RequireSpecific(lookup.Name), AllowMultipleToolCalls = false };
ChatMessage[] messages = [new(ChatRole.User, "Look up the weather in Lyon.")];
ChatResponse answer = await chat.GetResponseAsync(messages, options);
var call = answer.Messages.SelectMany(message => message.Contents).OfType<FunctionCallContent>().Single();
if (call.Name != lookup.Name || call.Arguments is null || !call.Arguments.TryGetValue("city", out var value) ||
    value is not JsonElement { ValueKind: JsonValueKind.String } city ||
    !string.Equals(city.GetString(), "Lyon", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("The example only supplies fixture weather for Lyon.");

ChatMessage result = new(ChatRole.Tool, [new FunctionResultContent(call.CallId, new { condition = "clear" })]);
ChatMessage[] continuation = [.. messages, .. answer.Messages, result];
Console.WriteLine((await chat.GetResponseAsync(continuation, new ChatOptions { Tools = [lookup], ToolMode = ChatToolMode.None })).Text);
return 0;
