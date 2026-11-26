using OD.AI;
using SampleSupport;

if (args is not [var reference])
{
    Console.Error.WriteLine("Usage: Account.Catalogue <reference>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    IsAppOpenSource = false,
    ChatGptAccount = new ChatGptAccountOptions("OD.AI Samples", new WindowsSampleVault("account"))
});
var target = new ChatTarget(ChatProvider.ChatGptAccount, "catalogue")
{
    Authentication = ChatAuthentication.AccountSession,
    CredentialReference = reference
};
var catalogue = await ai.GetModelCatalogueAsync(target);
Console.WriteLine(string.Join(Environment.NewLine, catalogue.Models));
return 0;
