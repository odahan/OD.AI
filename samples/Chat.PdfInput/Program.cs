using Microsoft.Extensions.AI;
using OD.AI;

if (args is not [var model, var file])
{
    Console.Error.WriteLine("Usage: Chat.PdfInput <model> <file>");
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
var pdf = new DataContent(await File.ReadAllBytesAsync(file), "application/pdf") { Name = Path.GetFileName(file) };
var message = new ChatMessage(ChatRole.User, [new TextContent("Summarize this document in one sentence."), pdf]);
Console.WriteLine((await chat.GetResponseAsync([message])).Text);
return 0;
