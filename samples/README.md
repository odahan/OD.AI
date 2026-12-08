# OD.AI executable samples

Each small project illustrates one public operation or integration pattern. Open its `Program.cs` for the runnable source or use the README for the command, requirements, and expected result. Projects reference the library source in this repository so the index reflects the code you build.

Run from the repository root with .NET 10 installed. WPF and the protected-vault samples run on Windows. Cloud examples use environment variables for credentials and can consume provider quota. Model administration examples require an explicit model or job and require `--apply` for writes. All local destinations are specified in the command or in the sample source.

```powershell
dotnet build OD.AI.slnx -m:1
dotnet run --project samples/Chat.Basic -- "<installed-ollama-model>"
```

## Feature index

### Chat

| Sample | What it shows | Source |
| --- | --- | --- |
| [Chat.Basic](Chat.Basic/README.md) | Ask a local Ollama model one question. | [Program.cs](Chat.Basic/Program.cs) |
| [Chat.Streaming](Chat.Streaming/README.md) | Print visible text as a chat response arrives. | [Program.cs](Chat.Streaming/Program.cs) |
| [Chat.Options](Chat.Options/README.md) | Set per-request generation options. | [Program.cs](Chat.Options/Program.cs) |
| [Chat.Compatible](Chat.Compatible/README.md) | Chat on an explicit OpenAI-compatible server. | [Program.cs](Chat.Compatible/Program.cs) |
| [Chat.OpenAi](Chat.OpenAi/README.md) | Resolve an OpenAI API key through the host. | [Program.cs](Chat.OpenAi/Program.cs) |
| [Chat.Claude](Chat.Claude/README.md) | Select the native Anthropic Messages provider. | [Program.cs](Chat.Claude/Program.cs) |

### Discovery

| Sample | What it shows | Source |
| --- | --- | --- |
| [Chat.Connection](Chat.Connection/README.md) | Check reachability without sending a chat request. | [Program.cs](Chat.Connection/Program.cs) |
| [Chat.Catalogue](Chat.Catalogue/README.md) | Read model discovery status and exact model identifiers. | [Program.cs](Chat.Catalogue/Program.cs) |
| [Chat.Capabilities](Chat.Capabilities/README.md) | Read the adapter's capability assessment for one target. | [Program.cs](Chat.Capabilities/Program.cs) |
| [Chat.ValidateTarget](Chat.ValidateTarget/README.md) | Validate a target configuration locally. | [Program.cs](Chat.ValidateTarget/Program.cs) |

### Diagnostics

| Sample | What it shows | Source |
| --- | --- | --- |
| [Chat.Cancellation](Chat.Cancellation/README.md) | Observe a caller cancellation at client acquisition. | [Program.cs](Chat.Cancellation/Program.cs) |
| [Chat.Diagnostics](Chat.Diagnostics/README.md) | Receive structured OD.AI events. | [Program.cs](Chat.Diagnostics/Program.cs) |
| [Chat.SessionStatistics](Chat.SessionStatistics/README.md) | Read statistics from the active chat client. | [Program.cs](Chat.SessionStatistics/Program.cs) |

### Profiles

| Sample | What it shows | Source |
| --- | --- | --- |
| [Profiles.Memory](Profiles.Memory/README.md) | Register a context-scoped alias and acquire a client by alias. | [Program.cs](Profiles.Memory/Program.cs) |
| [Profiles.Save](Profiles.Save/README.md) | Save a new file-backed profile. | [Program.cs](Profiles.Save/Program.cs) |
| [Profiles.Load](Profiles.Load/README.md) | Read the target and revision of a saved profile. | [Program.cs](Profiles.Load/Program.cs) |
| [Profiles.Update](Profiles.Update/README.md) | Update a saved profile using its observed revision. | [Program.cs](Profiles.Update/Program.cs) |
| [Profiles.OpenClient](Profiles.OpenClient/README.md) | Acquire a chat client from a saved alias. | [Program.cs](Profiles.OpenClient/Program.cs) |
| [Profiles.StageApiKey](Profiles.StageApiKey/README.md) | Commit a new profile and store its API key by opaque reference. | [Program.cs](Profiles.StageApiKey/Program.cs) |

### Advanced chat

| Sample | What it shows | Source |
| --- | --- | --- |
| [Chat.StructuredOutput](Chat.StructuredOutput/README.md) | Request and validate one JSON object against a schema. | [Program.cs](Chat.StructuredOutput/Program.cs) |
| [Chat.ImageInput](Chat.ImageInput/README.md) | Attach one PNG to a chat message. | [Program.cs](Chat.ImageInput/Program.cs) |
| [Chat.PdfInput](Chat.PdfInput/README.md) | Attach one PDF document to a chat message. | [Program.cs](Chat.PdfInput/Program.cs) |
| [Chat.ToolCall](Chat.ToolCall/README.md) | Read one function call proposed by the model. | [Program.cs](Chat.ToolCall/Program.cs) |
| [Chat.ToolResult](Chat.ToolResult/README.md) | Return one correlated function result to the model. | [Program.cs](Chat.ToolResult/Program.cs) |

### Embeddings

| Sample | What it shows | Source |
| --- | --- | --- |
| [Embeddings.Generate](Embeddings.Generate/README.md) | Generate a vector for one input. | [Program.cs](Embeddings.Generate/Program.cs) |
| [Embeddings.Compatible](Embeddings.Compatible/README.md) | Generate a vector through an explicit compatible endpoint. | [Program.cs](Embeddings.Compatible/Program.cs) |
| [Embeddings.Capability](Embeddings.Capability/README.md) | Check the adapter's embedding capability. | [Program.cs](Embeddings.Capability/Program.cs) |

### Decisions

| Sample | What it shows | Source |
| --- | --- | --- |
| [Decision.Choose](Decision.Choose/README.md) | Choose one named option. | [Program.cs](Decision.Choose/Program.cs) |
| [Decision.Binary](Decision.Binary/README.md) | Ask a binary question. | [Program.cs](Decision.Binary/Program.cs) |
| [Decision.Score](Decision.Score/README.md) | Score a state against ordered levels. | [Program.cs](Decision.Score/Program.cs) |
| [Decision.Jev](Decision.Jev/README.md) | Select the official TypeSafe Jev provider. | [Program.cs](Decision.Jev/Program.cs) |

### Reranking

| Sample | What it shows | Source |
| --- | --- | --- |
| [Rerank.Documents](Rerank.Documents/README.md) | Rank candidate documents for one query. | [Program.cs](Rerank.Documents/Program.cs) |

### Speech

| Sample | What it shows | Source |
| --- | --- | --- |
| [Speech.Transcribe](Speech.Transcribe/README.md) | Transcribe one WAV recording. | [Program.cs](Speech.Transcribe/Program.cs) |
| [Speech.Synthesize](Speech.Synthesize/README.md) | Generate an MP3 from a short text. | [Program.cs](Speech.Synthesize/Program.cs) |

### Images

| Sample | What it shows | Source |
| --- | --- | --- |
| [Images.Generate](Images.Generate/README.md) | Generate one image and write its encoded bytes. | [Program.cs](Images.Generate/Program.cs) |

### Integration

| Sample | What it shows | Source |
| --- | --- | --- |
| [Integration.Agent](Integration.Agent/README.md) | Pass an acquired IChatClient to Microsoft Agent Framework. | [Program.cs](Integration.Agent/Program.cs) |

### Ollama administration

| Sample | What it shows | Source |
| --- | --- | --- |
| [Ollama.Inventory](Ollama.Inventory/README.md) | Read installed and resident inventories. | [Program.cs](Ollama.Inventory/Program.cs) |
| [Ollama.Inspect](Ollama.Inspect/README.md) | Inspect the state and metadata of a specific tag. | [Program.cs](Ollama.Inspect/Program.cs) |
| [Ollama.Pull](Ollama.Pull/README.md) | Download one explicitly approved Ollama tag. | [Program.cs](Ollama.Pull/Program.cs) |
| [Ollama.Load](Ollama.Load/README.md) | Load one installed tag with a requested context length. | [Program.cs](Ollama.Load/Program.cs) |
| [Ollama.Unload](Ollama.Unload/README.md) | Request expiration for one explicitly approved tag. | [Program.cs](Ollama.Unload/Program.cs) |

### LM Studio administration

| Sample | What it shows | Source |
| --- | --- | --- |
| [LmStudio.Inventory](LmStudio.Inventory/README.md) | Read installed models and exact resident instance IDs. | [Program.cs](LmStudio.Inventory/Program.cs) |
| [LmStudio.Download](LmStudio.Download/README.md) | Start a download from one explicit source. | [Program.cs](LmStudio.Download/Program.cs) |
| [LmStudio.DownloadStatus](LmStudio.DownloadStatus/README.md) | Read one point-in-time download job status. | [Program.cs](LmStudio.DownloadStatus/Program.cs) |
| [LmStudio.Load](LmStudio.Load/README.md) | Load one installed model by its catalogue key. | [Program.cs](LmStudio.Load/Program.cs) |
| [LmStudio.Unload](LmStudio.Unload/README.md) | Unload the exact resident instance supplied by the operator. | [Program.cs](LmStudio.Unload/Program.cs) |

### ChatGPT account

| Sample | What it shows | Source |
| --- | --- | --- |
| [Account.Status](Account.Status/README.md) | Read the local authorization state for one account reference. | [Program.cs](Account.Status/Program.cs) |
| [Account.SignIn](Account.SignIn/README.md) | Launch the provider sign-in flow explicitly. | [Program.cs](Account.SignIn/Program.cs) |
| [Account.SignOut](Account.SignOut/README.md) | Revoke an account registration and clear its local session. | [Program.cs](Account.SignOut/Program.cs) |
| [Account.Catalogue](Account.Catalogue/README.md) | Read the catalogue tied to a signed-in account. | [Program.cs](Account.Catalogue/Program.cs) |
| [Account.Chat](Account.Chat/README.md) | Send a chat request using an existing account registration. | [Program.cs](Account.Chat/Program.cs) |

### WPF

| Sample | What it shows | Source |
| --- | --- | --- |
| [Wpf.OpenEditor](Wpf.OpenEditor/README.md) | Open the built-in modal profile editor. | [Program.cs](Wpf.OpenEditor/Program.cs) |
| [Wpf.ProviderSelection](Wpf.ProviderSelection/README.md) | Configure the providers offered by the host. | [Program.cs](Wpf.ProviderSelection/Program.cs) |
| [Wpf.TestConnection](Wpf.TestConnection/README.md) | Bind the WPF reachability command to a button. | [Program.cs](Wpf.TestConnection/Program.cs) |
| [Wpf.DiscoverModels](Wpf.DiscoverModels/README.md) | Bind the discover command and display its model catalogue. | [Program.cs](Wpf.DiscoverModels/Program.cs) |
| [Wpf.SaveProfile](Wpf.SaveProfile/README.md) | Save a new file-backed profile through a WPF command. | [Program.cs](Wpf.SaveProfile/Program.cs) |
| [Wpf.LoadProfile](Wpf.LoadProfile/README.md) | Load a saved profile through a WPF command. | [Program.cs](Wpf.LoadProfile/Program.cs) |
| [Wpf.CancelDiscovery](Wpf.CancelDiscovery/README.md) | Cancel a running editor command with the MVVM cancellation command. | [Program.cs](Wpf.CancelDiscovery/Program.cs) |

## Complete applications

- [OllamaCli](OllamaCli/Program.cs) — A complete command-line Ollama client with cancellation and error handling.
- [GraniteTranslate](GraniteTranslate/Program.cs) — Translates a built-in English example into French when run without arguments. Supply text as an argument to translate from French to English, or pass `--to-french` for English input. To read piped text, run `dotnet run --project samples/GraniteTranslate -- --stdin` from the repository root.

## Qualification

The console examples, WPF examples and complete applications build with the solution. The [existing test suites](../tests) cover provider wire contracts, cancellation, failure cases and WPF commands with fixtures. Real-provider examples are operator-run and use the prerequisites in each README. The administration examples expect an isolated test instance for changes.

Run [Verify.ps1](Verify.ps1) from the repository root to check the catalogue, build the solution, and run the console smoke checks without contacting providers.

```powershell
pwsh -File samples/Verify.ps1
```

The ChatGPT account and profile-key samples use a [Windows DPAPI vault](./_Shared/WindowsSampleVault.cs). The account samples are integration templates with live account mode disabled. An eligible host supplies its own registration and uses the account reference to select a locally stored record. The WPF projects share [dispatcher and window setup](./_Shared/WpfSampleHost.cs).
