# OD.AI — Use cases and C# examples

> **Historical design baseline, November 24, 2026.** D-003 records owner approval of the usage scenarios. The pseudo-C# illustrates the proposed API at that stage and includes signatures and types that differ from the released API. Use the [developer guide](DeveloperGuide.html) and the [runnable sample catalog](../samples/README.md) for current examples.

## Usage Contract

OD.AI directly returns a `Microsoft.Extensions.AI.IChatClient`, which the host can use for a complete response, a stream, or a `ChatClientAgent` MAF. The host keeps its messages, instructions, tools, and MAF sessions. The OD.AI core remains usable from a simple .NET CLI without WPF, DI container, or MAF dependency. [IChatClient Contract](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.ichatclient) · [Agents backed by a chat client](https://learn.microsoft.com/en-us/agent-framework/concepts/agents/)

OD.AI operations are asynchronous and execute their work off the main thread, including acquisition from an in-memory configuration. The API yields to the caller during validation, resolution, storage access, and provider operations. OD.AI does not depend on any UI dispatcher. In WPF, the ViewModel can resume on its dispatcher after `await` to modify the screen. The host can also launch multiple requests in parallel with independent targets and cancellations.

Acquire a fixed client its provider, its destination, its model, and applicable profile values. Acquisition is distinct from the actual connection, discovery, interactive authentication, and inference. It sends no prompt, launches no browser, and installs or pre-warms no model. The required credentials are resolved at the time of an authorized operation. An unknown, disabled, or invalid target produces an explicit error. A failure does not change the destination.

A client is acquired for a MAF request or execution. Its owner retains the client until the end of the flow and releases it once. Settings and transports may live longer. The `Dispose()` synchronous imposed by `IChatClient` immediately marks the client as released and schedules the cleanup outside the calling thread. It does not wait for I/O or background tasks. If the host needs to wait for the cleanup, an explicit operation such as `DisposeChatClientAsync` can do so in a variant of the path where it replaces `using`. The asynchronous closure of the context waits for the end of its cleanups with a documented delay. The proof of ownership must include the dedicated MAF version and test consumer. [Release and concurrency in IChatClient](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.ichatclient)

The `text`, `ct`, `configuredModel`, `selectedModel` values and the services named in the examples are provided by the host application. Each example constitutes an independent path.

## UC-01 — Utility, one-line creation

After adding the NuGet dependency and imports, the utility indicates the engine and the model in the creation line. The local Ollama path uses the usual loopback endpoint by default. The model is chosen by the host.

```csharp
using IChatClient client = await OdAi.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, configuredModel), ct);
ChatResponse response = await client.GetResponseAsync(text, cancellationToken: ct);
```

This configuration can remain anonymous and ephemeral. The path does not open any profile registry or configuration file. In the absence of the requested model, the call returns the corresponding error. A utility can handle this error or offer another model to the user.

## UC-02 — Direct configuration and explicit options

A host chooses an authorized server and indicates the reusable parameters. Each call retains the possibility to override an option when the target accepts it.

```csharp
var target = new ChatTarget(ChatProvider.Ollama, configuredModel)
{
    Endpoint = ollamaServerUri,
    RequestTimeout = TimeSpan.FromSeconds(45),
    Defaults = new ChatOptions { Temperature = 0.3f, MaxOutputTokens = 300 }
};

using IChatClient client = await OdAi.CreateChatClientAsync(target, ct);
var requestOptions = new ChatOptions { Temperature = 0f };
ChatResponse response = await client.GetResponseAsync(text, requestOptions, ct);
```

An option specified in the request takes precedence over the target setting. The explicit temperature of zero is kept and the target's output budget remains applicable. OD.AI takes a snapshot of the useful data and processes each call independently. The choice of a private HTTP destination without a secret, when required, goes through an explicit permission from the host.

## UC-03 — In-memory reuse

If the caller already possesses a `ChatTarget` object, it can pass it again to the client creation. To share a setting between several components, the host can also give it an alias in an OD.AI context that belongs to it.

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions(), ct);
await ai.SetMemoryProfileAsync("quick-summary", target, ct);

using IChatClient client = await ai.CreateChatClientAsync("quick-summary", ct);
ChatResponse response = await client.GetResponseAsync(text, cancellationToken: ct);
```

The alias designates an in-memory configuration. Its update affects subsequent acquisitions and the context creates no file. A missing alias results in a resolution error, even if the same name exists in a configured storage.

## UC-04 — Explicit profile saving and retrieval

The host chooses its storage. In this example, a WPF test consumer saves a setting on user action and then resolves it at each acquisition. Secrets have their own storage, associated with the application.

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    ProfileStore = hostProfileStore,
    CredentialStore = hostCredentialStore
}, ct);

var target = new ChatTarget(ChatProvider.OpenAiCompatible, selectedModel)
{
    Endpoint = selectedEndpoint,
    CredentialReference = savedCredentialReference
};

await ai.SaveProfileAsync("textaid-writing", target, ct); // Explicit Save action
using IChatClient client = await ai.CreateChatClientFromStoreAsync("textaid-writing", ct);
ChatResponse response = await client.GetResponseAsync(text, cancellationToken: ct);
```

After restarting, the same storage makes the profile available. The profile JSON may contain an opaque reference to the secret. The absence of storage, profile, or credential requires an actionable error. Reading and saving are cancelable operations. The disk recall does not overwrite a configuration of the same name in memory.

## UC-05 — Transition to MAF and cancelable flow

A MAF test program can obtain a client for the execution of an agent whose composition remains within the application. Its argument `profileAlias` designates a memory profile in the already configured `ai` context.

```csharp
using IChatClient client = await ai.CreateChatClientAsync(profileAlias, ct);
AIAgent agent = new ChatClientAgent(client, instructions: "Summarize the supplied text.");
var result = await agent.RunAsync(text, cancellationToken: ct);
```

The same acquisition covers direct inference with a stream. The loop remains within the scope of the client, even if the token is canceled or the host stops its enumeration.

```csharp
using IChatClient client = await ai.CreateChatClientAsync(profileAlias, ct);
await foreach (ChatResponseUpdate update in client.GetStreamingResponseAsync(text, cancellationToken: ct))
{
    consumeUpdate(update);
}
```

For an interrupted response, the host retains the fragments already received and decides on the next steps. OD.AI does not return a successful end after a premature stop and does not launch a second generation after the start of the stream.

## UC-06 — Events to the host logger

The host receives events structured by an optional hook. It can write them to memory, send them to its existing log, filter them, or ignore them. A bridge to `ILogger` can serve hosts that use it.

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    EventSink = auditBuffer.AppendAsync
}, ct);

using IChatClient client = await ai.CreateChatClientAsync(target, ct);
ChatResponse response = await client.GetResponseAsync(text, cancellationToken: ct);
```

`EventSink` represents a function of type `Func<OdAiEvent, CancellationToken, ValueTask>`. It receives the events of the OD.AI contract, regardless of the installed provider. The coverage includes validation and target resolution, profile reads and writes, session and vault management at the operational level, provider operations, inference starts and ends, the first visible text, errors, delays, cancellations, interruptions, and release. The catalog extends to additional operations exposed by OD.AI. Events of a request share a correlation identifier. They may contain the duration, error category, and observed counters. Prompts, responses, secrets, account identifiers, sensitive URLs, and raw bodies remain outside the events.

Each context delivers its events in the background. No hook, or a slow or failing hook, prevents a request from completing. To reconcile delivery and response time, the proposal uses a bounded queue, a counter of discarded events viewable independently of the hook, and a bounded asynchronous flush operation for hosts that need it. In nominal operation, the host can collect all types of contract events. If its collector drops off, it can detect losses. The hook is not called on the WPF dispatcher. The host decides whether it wants to transfer an event to it for display.

## UC-07 — Sign in with ChatGPT at host's discretion

The application declares its status at the composition level. Here, `optedInProviders` contains the Sign in with ChatGPT provider. Authentication constitutes an explicit user action in the settings. The connection path and account callback use the vault of this host.

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    IsAppOpenSource = hostIsOpenSource,
    EnabledProviders = optedInProviders,
    CredentialStore = hostCredentialStore
}, ct);

await ai.SignInWithChatGptAsync(ct); // Explicit sign-in action
using IChatClient client = await ai.CreateChatClientAsync(
    new ChatTarget(ChatProvider.ChatGptSignIn, selectedModel), ct);
```

With `false`, OD.AI refuses account mode, even if a profile or the composition requests it. No browser or associated call starts. With `true`, the provider can be enabled by the host. Effective access continues to depend on registration, consent, and account rights. The proposal keeps `false` by default. [Official Sign in with ChatGPT documentation](https://developers.openai.com/siwc/quickstart)

## UC-08 — Read client statistics before its release

The host acquires a client, performs several calls, then consults the number of requests, their duration, and the usage provided by the engine. Token availability is indicated for each measurement. Another client acquired on the same profile has its own counters. See [LOT-015](../Specs/015-session-statistics/SPEC-015.md).

```csharp
using IChatClient client = await OdAi.CreateChatClientAsync(target, cancellationToken);
await client.GetResponseAsync(text, cancellationToken: cancellationToken);

ChatSessionSnapshot snapshot = client.GetService<ChatSessionStatistics>()!.GetSnapshot();
Console.WriteLine($"Input tokens: {snapshot.InputTokens.ObservedTokens?.ToString() ?? "unknown"}");
Console.WriteLine($"Usage coverage: {snapshot.InputTokens.CallsWithUsage}/{snapshot.EndedCalls}");
```

The report covers calls that reached a terminal state. Simultaneous call delays are added and tokens are aggregated according to the availability of each measurement. The host consults the report before releasing the client.

## UC-09 — Decide and reclassify results

The host acquires a `DecisionClient` on a TypeSafe or Ollama target compatible with System One. It can use a direct target or a memory or persistent alias. The client exposes `ChooseAsync` to select an option, `AskBinaryAsync` to obtain the probability of an affirmative response, and `ScoreAsync` to rate content on an ordered scale. The host chooses the threshold of a binary decision and releases the client with `await using`. [Example and limits](../src/OD.AI/Package.md#guided-decisions) · [LOT-016](../Specs/016-decisions-system-one/SPEC-016.md).

For a search, the host acquires a `RerankClient` for a Cohere target and transmits the request with its candidate documents. `RerankAsync` returns the original identifiers and the scores, in the order provided by Cohere. The host can limit the number of results and reuse a memory or persistent profile. [Example and limits](../src/OD.AI/Package.md#document-reranking) · [LOT-017](../Specs/017-reranking/SPEC-017.md).

## UC-10 — Generate or analyze media

The host uses a `SpeechTranscriber` to transcribe its WAV recording and a `SpeechSynthesizer` to generate an MP3 with the chosen voice. It retains ownership of the WAV stream. The MP3 is available in memory after the client is released. [Example and limits](../src/OD.AI/Package.md#speech-transcription-and-synthesis) · [LOT-018](../Specs/018-speech/SPEC-018.md).

To generate an image, the host transmits an instruction and chooses a result format declared compatible by the target. [LOT-019](../Specs/019-image-generation/SPEC-019.md).

## UC-11 — Leverage advanced chat capabilities

The host provides an image or a compatible document and requests an extraction compliant with a schema. When a model returns a tool call, the host decides to execute it and provide its result to the chat. See [LOT-020](../Specs/020-extended-chat/SPEC-020.md).

## Edge cases to make observable

| Situation | Expected behavior |
| --- | --- |
| Two simultaneous acquisitions and calls | Options, destinations, cancellation tokens, and independent correlated events. A slowdown in storage or a provider leaves the UI available. |
| Cancellation before resolution or during reading | The relevant operation ends with the appropriate cancellation. An interrupted backup retains an exploitable state and a canceled reading does not send a prompt. |
| Profile modified during a flow | The current flow keeps its target. The next acquisition uses the new settings. A credential revocation follows the documented policy of the provider and the host. |
| Creation with an invalid configuration or a forbidden target | Exploitable error at the relevant stage, without traffic to the forbidden target and without fallback. |
| Client closure during host execution | The normal scope waits for the end of the flow. An explicit premature stop makes the client unusable immediately and delegates the stop and resource release to the background processing. |
| Method called from a WPF interface | The library's work and hook notifications occur outside the UI thread. Any interface update is orchestrated by the ViewModel. |

## Candidate criteria for SAW 3.2

| Reference | Candidate Type | Expected Evidence |
| --- | --- | --- |
| UC-01/02 | AUTO | Compile a .NET 10 utility that declares, acquires, and owns its `IChatClient` in a single instruction, via simulated response. Verify the absence of store access, persistence, network at acquisition, and MAF/WPF dependency. Check engine, model, delay, and option priority. |
| UC-03/04 | AUTO | Same client type for direct target, memory alias, and persistent alias. Prove the independence of the two spaces, the callback after restart, the absence of implicit writing, the refusal of a missing configuration, and the cancellation of the read. |
| UC-05 | AUTO | Pass the client to MAF and execute a dummy response. Verify single release at the end, flow interruption without restart, concurrency of two requests, and absence of core dependency on MAF. |
| UC-01 to UC-07 | AUTO | Call from an STA thread with a controlled UI context. With instrumented stubs, verify the validation/resolution thread, storage, provider, hooks, and effective cleanup. Test a blocked provider and storage via a test signal to prove that the call returns an uncompleted task and that the UI thread continues to process messages. Do not require that the host continuation leaves its dispatcher. |
| UC-06 | AUTO | Compare the order of events for a catalog request, verify their correlation, and the absence of sensitive data. Inject a slow, blocked, faulty hook and a saturation. Check the independent issue of the request and the loss counter. |
| UC-07 | AUTO then HUMAN | Prove the absent, `false`, and `true` states with stubs and verify that the disabled account mode emits no associated calls. Then obtain a human verdict on the actual path of the dedicated OD.AI program with an identifiable version. |
| Set | HUMAN | Have the owner review the examples. Verify that a developer can choose the appropriate path, understand who releases the client, and hook their own logger from the document. |

The names of types and methods, the signaling of asynchronous cleanup, the event catalog, and the saturation policy remain proposals. The administration scenarios for models, embeddings, and graphic controls can be detailed at the time of specifying these surfaces, with the same principle of asynchronous execution.
