using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Rerank.Documents <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = (reference, _) => ValueTask.FromResult<OdAiCredential?>(
        reference == "cohere" && Environment.GetEnvironmentVariable("COHERE_API_KEY") is { } key
            ? new OdAiCredential(OdAiCredentialKind.ApiKey, key) : null)
});
var target = new ChatTarget(ChatProvider.Cohere, model)
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "cohere"
};
await using var client = await ai.CreateRerankClientAsync(target);
var results = await client.RerankAsync("How do I request a refund?",
    [new("reset", "Reset your password."), new("refund", "Request a refund for a duplicate charge.")]);
foreach (var result in results)
    Console.WriteLine($"{result.Id}: {result.RelevanceScore:F3}");
return 0;
