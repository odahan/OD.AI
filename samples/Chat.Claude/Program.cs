using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Chat.Claude <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = (reference, _) => ValueTask.FromResult<OdAiCredential?>(
        reference == "anthropic" && Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") is { } key
            ? new OdAiCredential(OdAiCredentialKind.ApiKey, key) : null)
});
var target = new ChatTarget(ChatProvider.Claude, model)
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "anthropic"
};
using var chat = await ai.CreateChatClientAsync(target);
Console.WriteLine((await chat.GetResponseAsync("Say hello in one sentence.")).Text);
return 0;
