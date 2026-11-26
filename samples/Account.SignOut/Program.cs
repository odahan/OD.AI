using OD.AI;
using SampleSupport;

if (args is not [var reference, "--sign-out"])
{
    Console.Error.WriteLine("Usage: Account.SignOut <reference> --sign-out");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    IsAppOpenSource = false,
    ChatGptAccount = new ChatGptAccountOptions("OD.AI Samples", new WindowsSampleVault("account"))
});
Console.WriteLine($"Revocation confirmed: {await ai.SignOutOfChatGptAsync(reference)}");
return 0;
