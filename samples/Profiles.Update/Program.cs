using OD.AI;

if (args is not [var file, var alias, var model])
{
    Console.Error.WriteLine("Usage: Profiles.Update <profile-file> <alias> <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions { ProfileStore = new JsonChatProfileStore(file) });
ChatProfile current = await ai.LoadProfileAsync(alias);
ChatProfile updated = await ai.SaveProfileAsync(alias, current.Target with { Model = model }, current.Revision);
Console.WriteLine($"Revision {updated.Revision}: {updated.Target.Model}");
return 0;
