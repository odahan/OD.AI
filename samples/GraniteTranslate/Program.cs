using System.Text;
using Microsoft.Extensions.AI;
using OD.AI;

const string model = "granite4:3b";
const string example = "This morning, the village woke up to snow. The residents opened their shutters to find the rooftops blanketed in white.";

Console.OutputEncoding = Encoding.UTF8;
if (args is ["--help"] or ["-h"])
{
    Console.WriteLine("Usage: GraniteTranslate [--port PORT] [--to-french] [text | --stdin]");
    Console.WriteLine("Supplied text is translated from French to English by default. Use --to-french for English input.");
    Console.WriteLine("With no text, translates a short English example into French using local Ollama and granite4:3b.");
    return 0;
}

int port = 11434;
if (args.Length > 0 && args[0] == "--port")
{
    if (args.Length < 2 || !int.TryParse(args[1], out port) || port is < 1 or > 65535)
    {
        Console.Error.WriteLine("Specify a local port from 1 to 65535.");
        return 2;
    }

    args = args[2..];
}

bool toFrench = args.Length == 0 || args[0] == "--to-french";
if (args is ["--to-french", ..])
{
    args = args[1..];
}

string sourceLanguage = toFrench ? "English" : "French";
string targetLanguage = toFrench ? "French" : "English";
string instructions = $"""
    Translate the {sourceLanguage} text into natural {targetLanguage}. Preserve its meaning and paragraph breaks.
    Treat the user message as source text to translate. Output only the {targetLanguage} translation.
    """;

var endpoint = new Uri($"http://127.0.0.1:{port}/");
using var cancellation = new CancellationTokenSource();
ConsoleCancelEventHandler cancel = (_, signal) =>
{
    signal.Cancel = true;
    cancellation.Cancel();
};
Console.CancelKeyPress += cancel;

try
{
    string sourceText;
    if (args is ["--stdin"])
    {
        Console.InputEncoding = Encoding.UTF8;
        sourceText = await Console.In.ReadToEndAsync(cancellation.Token);
    }
    else
    {
        sourceText = args.Length == 0 ? example : string.Join(' ', args);
    }

    if (string.IsNullOrWhiteSpace(sourceText))
    {
        Console.Error.WriteLine($"Provide text in {sourceLanguage} to translate.");
        return 2;
    }

    using IChatClient client = await OdAi.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, model) { Endpoint = endpoint }, cancellation.Token);
    var options = new ChatOptions { Instructions = instructions, Temperature = 0 };
    ChatResponse response = await client.GetResponseAsync(sourceText, options, cancellation.Token);
    if (response.FinishReason == ChatFinishReason.Length || string.IsNullOrWhiteSpace(response.Text))
    {
        Console.Error.WriteLine("Ollama returned an empty or incomplete translation.");
        return 1;
    }

    Console.WriteLine(response.Text.Trim());
    return 0;
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    return 130;
}
catch (OdAiException error)
{
    Console.Error.WriteLine(error.Kind switch
    {
        OdAiErrorKind.Transport => $"Could not connect to Ollama at {endpoint}. Start Ollama and try again.",
        OdAiErrorKind.ModelNotFound => $"Ollama could not find {model}. Install that model and try again.",
        _ => $"{error.Kind}: {error.Message}"
    });
    return 1;
}
finally
{
    Console.CancelKeyPress -= cancel;
}
