using OD.AI;
using SampleSupport;

if (args is not [var reference, "--sign-in"])
{
    Console.Error.WriteLine("Usage: Account.SignIn <reference> --sign-in");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    IsAppOpenSource = false,
    ChatGptAccount = new ChatGptAccountOptions("OD.AI Samples", new WindowsSampleVault("account"))
});
Console.WriteLine(await ai.SignInWithChatGptAsync(reference));
return 0;
