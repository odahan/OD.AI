using OD.AI;

if (args is not [var model, var file])
{
    Console.Error.WriteLine("Usage: Speech.Transcribe <model> <file>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = (reference, _) => ValueTask.FromResult<OdAiCredential?>(
        reference == "elevenlabs" && Environment.GetEnvironmentVariable("ELEVENLABS_API_KEY") is { } key
            ? new OdAiCredential(OdAiCredentialKind.ApiKey, key) : null)
});
var target = new ChatTarget(ChatProvider.ElevenLabs, model)
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "elevenlabs"
};
await using var client = await ai.CreateSpeechTranscriberAsync(target);
await using Stream audio = File.OpenRead(file);
Console.WriteLine((await client.TranscribeAsync(audio)).Text);
return 0;
