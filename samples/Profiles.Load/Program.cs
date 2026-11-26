using OD.AI;

if (args is not [var file, var alias])
{
    Console.Error.WriteLine("Usage: Profiles.Load <profile-file> <alias>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions { ProfileStore = new JsonChatProfileStore(file) });
ChatProfile profile = await ai.LoadProfileAsync(alias);
Console.WriteLine($"{profile.Alias}: {profile.Target.Model}, revision {profile.Revision}");
return 0;
