using OD.AI;

if (args is not [var endpoint, var model, "--apply"])
{
    Console.Error.WriteLine("Usage: Ollama.Unload <endpoint> <model> --apply");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
var target = new ChatTarget(ChatProvider.Ollama, model) { Endpoint = new Uri(endpoint) };
await using var admin = await ai.CreateOllamaModelAdministratorAsync(target,
    (request, _) => ValueTask.FromResult(request.Operation == OllamaModelOperation.Unload && request.Model == model));
var result = await admin.UnloadAsync();
Console.WriteLine($"Resident: {result.Observation.Resident}, confirmed: {result.DesiredStateObserved}");
return 0;
