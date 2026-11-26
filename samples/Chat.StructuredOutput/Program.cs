using System.Text.Json;
using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Chat.StructuredOutput <model>");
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
using var schema = JsonDocument.Parse("""
    {"type":"object","properties":{"answer":{"type":"string"}},"required":["answer"],"additionalProperties":false}
    """);
var options = new ChatOptions { ResponseFormat = ChatResponseFormat.ForJsonSchema(schema.RootElement, "answer") };
Console.WriteLine((await chat.GetResponseAsync("Give the capital of France.", options)).Text);
return 0;
