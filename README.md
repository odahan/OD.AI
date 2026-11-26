# OD.AI

OD.AI is a .NET 10 library for integrating local and hosted AI services. It provides a common configuration model for selecting providers and models, acquiring clients, saving profiles, and observing operations.

- **OD.AI** provides the core APIs. Chat clients implement `Microsoft.Extensions.AI.IChatClient` and can be passed to consumers such as Microsoft Agent Framework.
- **OD.AI.Wpf** adds an optional Windows editor for testing connections, discovering models, and saving profiles.

## Run your first example

Install the .NET 10 SDK specified in [global.json](global.json). Start Ollama locally and choose an installed chat model. From the repository root, run the following command with its exact model identifier.

```shell
dotnet run --project samples/Chat.Basic -- "<model>"
```

The [Chat.Basic sample](samples/Chat.Basic/README.md) asks the model a question and prints the answer. The integration code uses the standard .NET chat interface.

```csharp
using Microsoft.Extensions.AI;
using OD.AI;

using IChatClient chat = await OdAi.CreateChatClientAsync(
    new ChatTarget(ChatProvider.Ollama, model));

var answer = await chat.GetResponseAsync("Why is the sky blue? Answer in one sentence.");
Console.WriteLine(answer.Text);
```

Here, `model` is the installed Ollama model identifier. The sample projects reference the library source in this repository.

## Explore the examples

| Area | Example projects |
| --- | --- |
| Chat | [Streaming](samples/Chat.Streaming/README.md), [OpenAI API](samples/Chat.OpenAi/README.md), [Claude](samples/Chat.Claude/README.md), [LM Studio and other OpenAI-compatible endpoints](samples/Chat.Compatible/README.md) |
| Advanced chat | [Structured output](samples/Chat.StructuredOutput/README.md), [PDF input](samples/Chat.PdfInput/README.md), [Tool calls](samples/Chat.ToolCall/README.md) |
| Other AI capabilities | [Embeddings](samples/Embeddings.Generate/README.md), [Guided decisions](samples/Decision.Choose/README.md), [Reranking](samples/Rerank.Documents/README.md), [Transcription](samples/Speech.Transcribe/README.md), [Image generation](samples/Images.Generate/README.md) |
| Configuration and local engines | [Persistent profiles](samples/Profiles.Save/README.md), [WPF editor](samples/Wpf.OpenEditor/README.md), [Ollama inventory](samples/Ollama.Inventory/README.md), [LM Studio inventory](samples/LmStudio.Inventory/README.md) |

The [full sample catalog](samples/README.md) includes run commands and prerequisites for each example. Check the [OD.AI package guide](src/OD.AI/Package.md) for provider-specific capabilities and the [WPF package guide](src/OD.AI.Wpf/Package.md) for editor integration.

## Developer guide and license

Open the [bilingual HTML developer guide](Docs/DeveloperGuide.html) from a local clone to switch between English and French. OD.AI is free for noncommercial use. Commercial use requires prior written permission from the author. See the [license](LICENSE).

## Build and test

Use Windows with the .NET 10 SDK to build and test the full solution, which includes WPF projects.

```shell
dotnet build OD.AI.slnx -m:1
dotnet test OD.AI.slnx -m:1
```

Before working on a project lot, read the [S.A.W. bootstrap](SAW-BOOTSTRAP.md).
