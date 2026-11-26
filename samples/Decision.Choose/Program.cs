using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Decision.Choose <model>");
    return 2;
}

await using var decision = await OdAi.CreateDecisionClientAsync(new ChatTarget(ChatProvider.Ollama, model));
var options = new Dictionary<string, string> { ["billing"] = "Payments", ["technical"] = "Software support" };
var choice = await decision.ChooseAsync("I was charged twice.", "Which team should handle this?", options);
Console.WriteLine($"{choice.Option} ({choice.Confidence:P0})");
return 0;
