using OD.AI;

if (args is not [var endpoint, var model, "--apply"])
{
    Console.Error.WriteLine("Usage: LmStudio.Load <endpoint> <model> --apply");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
await using var admin = await ai.CreateLmStudioModelAdministratorAsync(new Uri(endpoint),
    (request, _) => ValueTask.FromResult(request.Operation == LmStudioModelOperation.Load && request.Identifier == model));
var result = await admin.LoadAsync(model, new LmStudioLoadOptions(ContextLength: 512));
Console.WriteLine($"{result.InstanceId}: confirmed {result.DesiredStateObserved}");
return 0;
