using OD.AI;

if (args is not [var file, var alias])
{
    Console.Error.WriteLine("Usage: Profiles.OpenClient <profile-file> <alias>");
    return 2;
}

await using var ai = await OdAi.OpenAsync(new OdAiOptions { ProfileStore = new JsonChatProfileStore(file) });
using var chat = await ai.CreateChatClientFromStoreAsync(alias);
Console.WriteLine("Client acquired from persistent profile.");
return 0;
