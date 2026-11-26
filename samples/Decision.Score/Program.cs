using OD.AI;

if (args is not [var model])
{
    Console.Error.WriteLine("Usage: Decision.Score <model>");
    return 2;
}

await using var decision = await OdAi.CreateDecisionClientAsync(new ChatTarget(ChatProvider.Ollama, model));
var result = await decision.ScoreAsync("The payment page is down for all users.", "How urgent is this?",
    ["Routine", "Soon", "Immediate"]);
Console.WriteLine($"Urgency: {result.Score:F2} / 2");
return 0;
