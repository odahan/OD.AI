using OD.AI;

if (args is not [var endpoint])
{
    Console.Error.WriteLine("Usage: Chat.Catalogue <v1-url>");
    return 2;
}

await using var ai = await OdAi.OpenAsync();
var target = new ChatTarget(ChatProvider.OpenAiCompatible, "catalogue") { Endpoint = new Uri(endpoint) };
var catalogue = await ai.GetModelCatalogueAsync(target);
Console.WriteLine(catalogue.Status);
foreach (string id in catalogue.Models)
    Console.WriteLine(id);

return 0;
