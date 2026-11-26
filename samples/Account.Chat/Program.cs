using Microsoft.Extensions.AI;
using OD.AI;
using SampleSupport;

if (args is not [var reference, var model])
{
    Console.Error.WriteLine("Usage: Account.Chat <reference> <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    IsAppOpenSource = false,
    ChatGptAccount = new ChatGptAccountOptions("OD.AI Samples", new WindowsSampleVault("account"))
});
var target = new ChatTarget(ChatProvider.ChatGptAccount, model)
{
    Authentication = ChatAuthentication.AccountSession,
    CredentialReference = reference
};
using var chat = await ai.CreateChatClientAsync(target);
Console.WriteLine((await chat.GetResponseAsync("Reply with the single word PONG.")).Text);
return 0;
