using OD.AI;

if (args is not [var model, var voice, var output])
{
    Console.Error.WriteLine("Usage: Speech.Synthesize <model> <voice> <output>");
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
await using var client = await ai.CreateSpeechSynthesizerAsync(target);
var speech = await client.SynthesizeAsync("This is a short OD.AI example.", voice);
await File.WriteAllBytesAsync(output, speech.Audio);
Console.WriteLine(output);
return 0;
