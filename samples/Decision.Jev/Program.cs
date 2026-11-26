using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Decision.Jev <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = (reference, _) => ValueTask.FromResult<OdAiCredential?>(
        reference == "typesafe" && Environment.GetEnvironmentVariable("TYPESAFE_API_KEY") is { } key
            ? new OdAiCredential(OdAiCredentialKind.ApiKey, key) : null)
});
var target = new ChatTarget(ChatProvider.TypeSafe, model)
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "typesafe"
};
await using var decision = await ai.CreateDecisionClientAsync(target);
var result = await decision.AskBinaryAsync("The customer asks to cancel their subscription.", "Is this a cancellation request?");
Console.WriteLine($"Probability of true: {result.ProbabilityOfTrue:P0}");
return 0;
