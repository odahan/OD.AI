using OD.AI;

if (args is not [var endpoint, var source, "--apply"])
{
    Console.Error.WriteLine("Usage: LmStudio.Download <endpoint> <source> --apply");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
await using var admin = await ai.CreateLmStudioModelAdministratorAsync(new Uri(endpoint),
    (request, _) => ValueTask.FromResult(request.Operation == LmStudioModelOperation.Download && request.Identifier == source));
var download = await admin.StartDownloadAsync(source);
Console.WriteLine($"{download.State}: {download.JobId ?? "(no job ID)"}");
return 0;
