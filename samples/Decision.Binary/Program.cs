using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Decision.Binary <model>");
    return 2;
}

await using var decision = await OdAi.CreateDecisionClientAsync(new ChatTarget(ChatProvider.Ollama, model));
var result = await decision.AskBinaryAsync("I was charged twice. Please refund one payment.", "Is a refund requested?");
Console.WriteLine($"Probability of true: {result.ProbabilityOfTrue:P0}");
return 0;
