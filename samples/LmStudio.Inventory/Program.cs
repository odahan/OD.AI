using OD.AI;

if (args is not [var endpoint])
{
    Console.Error.WriteLine("Usage: LmStudio.Inventory <endpoint>");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
await using var admin = await ai.CreateLmStudioModelAdministratorAsync(new Uri(endpoint));
var catalogue = await admin.GetInventoryAsync();
foreach (var entry in catalogue.Models)
    Console.WriteLine($"{entry.Key}: {string.Join(", ", entry.LoadedInstances.Select(instance => instance.Id))}");
return 0;
