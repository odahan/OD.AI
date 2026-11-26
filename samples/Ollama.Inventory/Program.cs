using OD.AI;

if (args is not [var endpoint, var model])
{
    Console.Error.WriteLine("Usage: Ollama.Inventory <endpoint> <model>");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
var target = new ChatTarget(ChatProvider.Ollama, model) { Endpoint = new Uri(endpoint) };
await using var admin = await ai.CreateOllamaModelAdministratorAsync(target);
var state = await admin.GetInventoryAsync();
Console.WriteLine($"Installed: {Format(state.Installed)}");
Console.WriteLine($"Resident: {Format(state.Resident)}");
return 0;

static string Format(OllamaInventorySnapshot snapshot) =>
    snapshot.Models is null ? "unavailable" : string.Join(", ", snapshot.Models.Select(model => model.Model));
