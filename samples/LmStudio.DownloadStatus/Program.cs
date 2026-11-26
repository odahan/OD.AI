using OD.AI;

if (args is not [var endpoint, var job])
{
    Console.Error.WriteLine("Usage: LmStudio.DownloadStatus <endpoint> <job>");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
await using var admin = await ai.CreateLmStudioModelAdministratorAsync(new Uri(endpoint));
var progress = await admin.GetDownloadStatusAsync(job);
Console.WriteLine($"{progress.State}: {progress.DownloadedBytes}/{progress.TotalBytes} bytes");
return 0;
