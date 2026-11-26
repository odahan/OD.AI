using OD.AI;

if (args is not [var endpoint, var instance, "--apply"])
{
    Console.Error.WriteLine("Usage: LmStudio.Unload <endpoint> <instance> --apply");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
await using var admin = await ai.CreateLmStudioModelAdministratorAsync(new Uri(endpoint),
    (request, _) => ValueTask.FromResult(request.Operation == LmStudioModelOperation.Unload && request.Identifier == instance));
var result = await admin.UnloadAsync(instance);
Console.WriteLine($"{result.InstanceId}: confirmed {result.DesiredStateObserved}");
return 0;
