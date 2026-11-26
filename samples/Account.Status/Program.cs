using OD.AI;
using SampleSupport;

if (args is not [var reference])
{
    Console.Error.WriteLine("Usage: Account.Status <reference>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    IsAppOpenSource = false,
    ChatGptAccount = new ChatGptAccountOptions("OD.AI Samples", new WindowsSampleVault("account"))
});
Console.WriteLine(await ai.GetChatGptAccountStatusAsync(reference));
return 0;
