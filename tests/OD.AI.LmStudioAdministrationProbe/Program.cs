using OD.AI;

if (args.Length is < 3 or > 5 || !Uri.TryCreate(args[0], UriKind.Absolute, out Uri? endpoint) || !endpoint.IsLoopback)
{
    Console.Error.WriteLine("Usage: <local-native-v1-url> <download-source> <resident-control-model> [quantization-or-dash] [installed-test-model]");
    return 2;
}

string source = args[1];
string controlKey = args[2];
string? quantization = args.Length >= 4 && args[3] != "-" ? args[3] : null;
string? selectedModel = args.Length == 5 ? args[4] : null;
string? authorizedLoad = null;
string? authorizedUnload = null;
using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(4));
Console.CancelKeyPress += (_, signal) =>
{
    signal.Cancel = true;
    deadline.Cancel();
};
CancellationToken token = deadline.Token;
await using var context = await OdAi.OpenAsync(cancellationToken: token);
await using var administrator = await context.CreateLmStudioModelAdministratorAsync(endpoint, (request, _) =>
    ValueTask.FromResult(request.Endpoint == endpoint && (request.Operation switch
    {
        LmStudioModelOperation.Download => request.Identifier == source && request.Quantization == quantization,
        LmStudioModelOperation.Load => request.Identifier == authorizedLoad,
        LmStudioModelOperation.Unload => request.Identifier == authorizedUnload,
        _ => false
    })), requestTimeout: TimeSpan.FromSeconds(35), cancellationToken: token);
await using var observer = await context.CreateLmStudioModelAdministratorAsync(endpoint, cancellationToken: token);

LmStudioModelInventory before = await observer.GetInventoryAsync(token);
string[] controlInstances = FindInstances(before, controlKey);
if (controlInstances.Length == 0)
    throw new InvalidOperationException("The control model has no resident instance.");
Console.WriteLine($"Control before: {string.Join(", ", controlInstances)}");

LmStudioDownloadProgress progress = await administrator.StartDownloadAsync(source, quantization, token);
Console.WriteLine($"Download start: {progress.State}, job {progress.JobId ?? "(none)"}");
while (progress.State is LmStudioDownloadState.Downloading or LmStudioDownloadState.Paused)
{
    await Task.Delay(TimeSpan.FromMilliseconds(400), token);
    progress = await administrator.GetDownloadStatusAsync(progress.JobId!, token);
    Console.WriteLine($"Download status: {progress.State}, {progress.DownloadedBytes}/{progress.TotalBytes} bytes");
}
if (progress.State is not (LmStudioDownloadState.Completed or LmStudioDownloadState.AlreadyDownloaded))
    throw new InvalidOperationException($"The model download ended with state {progress.State}.");

var previousKeys = before.Models.Select(model => model.Key).ToHashSet(StringComparer.Ordinal);
using var indexing = CancellationTokenSource.CreateLinkedTokenSource(token);
indexing.CancelAfter(TimeSpan.FromSeconds(20));
LmStudioInstalledModel? observedModel = null;
while (observedModel is null)
{
    LmStudioModelInventory installed = await observer.GetInventoryAsync(indexing.Token);
    CheckControl(installed);
    observedModel = installed.Models.SingleOrDefault(model => selectedModel is not null
        ? model.Key == selectedModel : !previousKeys.Contains(model.Key));
    if (observedModel is null)
        await Task.Delay(TimeSpan.FromMilliseconds(400), indexing.Token);
}
LmStudioInstalledModel model = observedModel;
if (model.Key == controlKey || model.LoadedInstances.Count != 0)
    throw new InvalidOperationException("The designated test model must be separate and have no resident instance.");

authorizedLoad = model.Key;
Console.WriteLine($"Test model installed: {model.Key} ({model.SizeBytes} bytes)");
string? acknowledgedInstance = null;
try
{
    LmStudioResidenceResult load = await administrator.LoadAsync(model.Key, new(ContextLength: 128), token);
    acknowledgedInstance = load.InstanceId;
    Console.WriteLine($"Load acknowledged: {load.InstanceId}, context {load.AppliedSettings?.ContextLength}, observed {load.DesiredStateObserved}");
    if (load.DesiredStateObserved != true || load.Inventory is null)
        throw new InvalidOperationException("The load acknowledgement was not confirmed by the native catalogue.");
    CheckControl(load.Inventory);
    var loaded = load.Inventory.Models.Single(entry => entry.Key == model.Key).LoadedInstances.Single();
    if (loaded.Id != load.InstanceId || loaded.Settings.ContextLength != 128 || controlInstances.Contains(loaded.Id))
        throw new InvalidOperationException("The loaded identity or observed context differs from the requested test.");
    LmStudioModelInventory independent = await observer.GetInventoryAsync(token);
    CheckControl(independent);
    if (!FindInstances(independent, model.Key).Contains(load.InstanceId, StringComparer.Ordinal))
        throw new InvalidOperationException("The separate observer did not find the loaded instance.");
    Console.WriteLine($"Control during: {string.Join(", ", FindInstances(independent, controlKey))}");
}
finally
{
    using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(50));
    LmStudioModelInventory current = await administrator.GetInventoryAsync(cleanup.Token);
    string[] instances = FindInstances(current, model.Key);
    if (acknowledgedInstance is not null && instances.Contains(acknowledgedInstance, StringComparer.Ordinal))
    {
        authorizedUnload = acknowledgedInstance;
        if (controlInstances.Contains(authorizedUnload))
            throw new InvalidOperationException("The test and control instance IDs overlap.");
        LmStudioResidenceResult unload = await administrator.UnloadAsync(authorizedUnload, cleanup.Token);
        Console.WriteLine($"Unload acknowledged: {unload.InstanceId}, observed {unload.DesiredStateObserved}");
        if (unload.DesiredStateObserved != true)
            throw new InvalidOperationException("The unload acknowledgement was not confirmed by the native catalogue.");
    }

    LmStudioModelInventory after = await observer.GetInventoryAsync(cleanup.Token);
    CheckControl(after);
    if (after.Models.Single(entry => entry.Key == model.Key).LoadedInstances.Count != 0)
        throw new InvalidOperationException("The test model still has a resident instance.");
    Console.WriteLine($"Control after: {string.Join(", ", FindInstances(after, controlKey))}");
    Console.WriteLine("Test model remains installed with no resident instance.");
}
return 0;

void CheckControl(LmStudioModelInventory inventory)
{
    if (!controlInstances.SequenceEqual(FindInstances(inventory, controlKey), StringComparer.Ordinal))
        throw new InvalidOperationException("The control model residence changed.");
}

static string[] FindInstances(LmStudioModelInventory inventory, string modelKey) =>
    inventory.Models.SingleOrDefault(model => model.Key == modelKey)?.LoadedInstances
        .Select(instance => instance.Id).Order(StringComparer.Ordinal).ToArray() ?? [];
