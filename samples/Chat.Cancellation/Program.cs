using OD.AI;

using var cancellation = new CancellationTokenSource();
cancellation.Cancel();

try
{
    using var chat = await OdAi.CreateChatClientAsync(
        new ChatTarget(ChatProvider.Ollama, "example"), cancellation.Token);
    return 1;
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    Console.WriteLine("Acquisition cancelled.");
    return 0;
}
