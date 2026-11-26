using OD.AI;

if (args is not [var model, var output])
{
    Console.Error.WriteLine("Usage: Images.Generate <model> <output>");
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
    CredentialReference = "openai",
    RequestTimeout = TimeSpan.FromMinutes(3)
};
await using var client = await ai.CreateImageGenerationClientAsync(target);
var image = await client.GenerateAsync("A small lighthouse at dawn.");
await File.WriteAllBytesAsync(output, image.Bytes);
Console.WriteLine(output);
return 0;
