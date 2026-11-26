using OD.AI;

if (args is not [var file, var alias, var model])
{
    Console.Error.WriteLine("Usage: Profiles.Save <profile-file> <alias> <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions { ProfileStore = new JsonChatProfileStore(file) });
ChatProfile profile = await ai.SaveProfileAsync(alias, new ChatTarget(ChatProvider.Ollama, model));
Console.WriteLine($"{profile.Alias}: revision {profile.Revision}");
return 0;
