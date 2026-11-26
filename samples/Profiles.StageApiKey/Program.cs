using OD.AI;
using SampleSupport;

if (args is not [var file, var alias, var model] || Environment.GetEnvironmentVariable("OPENAI_API_KEY") is not { } apiKey)
{
    Console.Error.WriteLine("Usage: Profiles.StageApiKey <profile-file> <alias> <model> (set OPENAI_API_KEY)");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    ProfileStore = new JsonChatProfileStore(file),
    ProfileCredentialWriter = new WindowsSampleVault("profile-keys")
});
var saved = await ai.SaveProfileWithApiKeyAsync(alias, new ChatTarget(ChatProvider.OpenAi, model), apiKey);
Console.WriteLine($"{saved.Profile.Alias}: revision {saved.Profile.Revision}");
return 0;
