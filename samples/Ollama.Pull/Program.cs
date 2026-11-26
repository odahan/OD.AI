using OD.AI;

if (args is not [var endpoint, var model, "--apply"])
{
    Console.Error.WriteLine("Usage: Ollama.Pull <endpoint> <model> --apply");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
var target = new ChatTarget(ChatProvider.Ollama, model) { Endpoint = new Uri(endpoint), RequestTimeout = TimeSpan.FromMinutes(10) };
await using var admin = await ai.CreateOllamaModelAdministratorAsync(target,
    (request, _) => ValueTask.FromResult(request.Operation == OllamaModelOperation.Pull && request.Model == model));
var result = await admin.PullAsync();
Console.WriteLine($"Installed: {result.Observation.Installed}, confirmed: {result.DesiredStateObserved}");
return 0;
