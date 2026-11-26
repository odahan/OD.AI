using Microsoft.Extensions.AI;
using OD.AI;

if (args.Length is < 2 or > 3)
{
    Console.Error.WriteLine("Usage: OllamaCli <model> <prompt> [endpoint]");
    return 2;
}

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, signal) =>
{
    signal.Cancel = true;
    cancellation.Cancel();
};

try
{
    var target = new ChatTarget(ChatProvider.Ollama, args[0])
    {
        Endpoint = args.Length == 3 ? new Uri(args[2], UriKind.Absolute) : null
    };
    using IChatClient client = await OdAi.CreateChatClientAsync(target, cancellation.Token);
    ChatResponse response = await client.GetResponseAsync(args[1], cancellationToken: cancellation.Token);
    Console.WriteLine(response.Text);
    return 0;
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    return 130;
}
catch (OdAiException error)
{
    Console.Error.WriteLine($"{error.Kind}: {error.Message}");
    return 1;
}
catch (UriFormatException)
{
    Console.Error.WriteLine("The endpoint must be a valid absolute URI.");
    return 2;
}
