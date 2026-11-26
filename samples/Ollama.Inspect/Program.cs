using OD.AI;

if (args is not [var endpoint, var model])
{
    Console.Error.WriteLine("Usage: Ollama.Inspect <endpoint> <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
var target = new ChatTarget(ChatProvider.Ollama, model) { Endpoint = new Uri(endpoint) };
await using var admin = await ai.CreateOllamaModelAdministratorAsync(target);
var inspection = await admin.InspectAsync();
Console.WriteLine($"Installed: {inspection.Observation.Installed}, resident: {inspection.Observation.Resident}");
if (inspection.Details is { } details)
    Console.WriteLine(string.Join(", ", details.Capabilities));
return 0;
