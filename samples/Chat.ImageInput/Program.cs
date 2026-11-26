using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model, var file])
{
    Console.Error.WriteLine("Usage: Chat.ImageInput <model> <file>");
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
var message = new ChatMessage(ChatRole.User,
    [new TextContent("Describe this image in one sentence."), new DataContent(await File.ReadAllBytesAsync(file), "image/png")]);
Console.WriteLine((await chat.GetResponseAsync([message])).Text);
return 0;
