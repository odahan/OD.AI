# OD.AI — Consolidated Specification v0.2

> **Historical design baseline, recorded on November 26, 2026.** This document records the design context for the initial lots. For the shipped API, provider coverage, and current release status, see the [developer guide](DeveloperGuide.html), [release notes](../RELEASE-NOTES.md), and [project status](../STATUS.md).

Autonomous scope according to D-005 and first distribution base defined by D-006. The decisions and qualifications of each lot are recorded in the [ledger](../LEDGER.md) and the [status](../STATUS.md).

## 1. Product and integration

OD.AI provides .NET hosts with an inference and configuration layer that encapsulates providers. The core targets .NET 10. It exposes `Microsoft.Extensions.AI.IChatClient` for chat, then `IEmbeddingGenerator` for vectorization. The baseline defined two public packages, `OD.AI` and `OD.AI.Wpf`. Tested versions and dependencies are attached to each delivery. The core is usable without WPF, without MAF and without DI container. The host can integrate MAF, inject services and use WPF controls based on its needs.

The API reads the same way for a utility without permanent configuration and for an advanced host. An immediate target suffices to acquire a client in one instruction, including release. Example of work signature from UC-01.

```csharp
using IChatClient client = await OdAi.CreateChatClientAsync(
    new ChatTarget(ChatProvider.Ollama, configuredModel), cancellationToken);
```

The host can then call the standard client or pass it to a MAF agent. It retains its messages, instructions, tools, sessions, histories and business decisions. The composition of chat or provider clients does not trigger any generation.

## 2. Targets, profiles and persistence

The provider describes a protocol and an access mode. A connection identifies a configured instance of this provider, with destination, delays and opaque credential reference if necessary. The model is identified in the context of this destination. A target associates the connection with the model and applicable options.

| Mode | Input | Effect |
| --- | --- | --- |
| Direct | Target, even anonymous | Immediate acquisition by the asynchronous API, without profile or access to storage. |
| Memory | Target already built or explicitly registered alias | Same acquisition. Aliases belong to the host context. An unknown alias signals a resolution error. |
| Persistent | Alias of a chosen profile, on the store configured by the host | Asynchronous read and acquisition. Saving is a distinct action. |

Memory and persistent spaces are explicit and independent. Connections and profiles specific to each application can be versioned in a structured format. When persistence is introduced, the proof covers atomic writing, old format, future format or unreadable, concurrency, and resumption after an interruption between vault and file. Exports are voluntary and credential references are re-associated by the host if necessary. A real store is provided by the host, with DPAPI or storage adapted to the environment as possible choices.

## 3. Execution, availability, and lifecycle

OD.AI operations are asynchronous. Their internal work, including validation, memory resolution, provider access, logging, and cleanup, remains outside the main thread. The caller can resume on its dispatcher to process a result. Concurrency of independent operations does not imply concurrent use of the same mutable profile. Acquisition captures a coherent snapshot of target and options. Any configuration modification applies to subsequent acquisitions. Revocation and cancellation policies remain explicit.

The host receives a `IChatClient` whose lifetime it owns. It keeps it until the end of the request, flow, or MAF execution. A statistics session corresponds to the lifetime of this instance and can cover several calls. `Dispose()` signals the end of use and schedules cleanup without blocking. The implementation lot fixes the mechanism allowing this cleanup to be awaited and tests the release of the client and transports. The residence of a model depends on separate operations. A client acquisition or release does not trigger any loading, unloading, or exchange with an inference service.

A cancellation, a timeout, and a remote error must remain identifiable. A flow stop is not a success. The host can exploit the fragments already received. No automatic second generation after the start of the flow and no automatic change of destination.

## 4. Providers and security

| Provider | Target contract |
| --- | --- |
| Native Ollama | Adapter common to loopback and network paths. Catalog of installed models, separate reachability, full chat, and streaming. Metadata and administration according to verified capabilities. |
| Official OpenAI API | API access via officially documented mode, model selection, and discovery when the contract allows. |
| OpenAI compatible | Declared endpoint, detected or entered model, explicit key or anonymous access depending on the server. Guarantees apply to operations and verified versions. |
| Claude (Anthropic) | Native target with API key, model catalog, full chat, and streaming via Messages. Advanced capabilities are qualified by model in LOT-021. |
| Sign in with ChatGPT | Distinct provider, host-activated. The non open source declaration disables the provider at the core level. The proposed configuration name is `IsAppOpenSource`, with `false` proposed by default. The declared eligible mode requires a specific application registration and effective user authorization. |
| TypeSafe and Ollama System One | Decision guided by a dedicated route. Qualification by endpoint, access, and model, including Jev at TypeSafe. |
| Cohere | API-key access to reranking. Qualification is recorded in LOT-017. |
| ElevenLabs | API-key access to transcription and speech synthesis. Qualification is recorded in LOT-018. |
| LM Studio | Generic chat via compatible mode after qualification. Native administration in a dedicated lot on verified versions and capabilities. |

Validate destination, URI schema, and authentication before exchange. HTTP loopback is authorized for a local engine. Private and secret-less HTTP usage requires explicit host agreement. Cloud or remote connections with secrets use HTTPS and normal certificate validation. A redirection must not transmit secrets to another origin. The core shares no credentials between applications or access modes.

## 5. Options, discovery, and capabilities

Options are resolved by field. An explicit request value takes precedence over the profile, then over values left to the provider. Explicitly preserve zero and false. Reject incompatible options when this incompatibility is known. A context window, an output budget, and a loading option are distinct concepts.

A capability is supported, unsupported, or unknown with a provenance applicable to the provider, the endpoint, the access mode, and the model. Capabilities can cover chat, stream, embeddings, decision, reranking, transcription, text-to-speech, image generation, tool calls, multimodality, structured outputs, and management operations. Successively distinguish target validation, reachability check, catalog, and effective availability for an operation. An empty catalog, an unsupported catalog, and a failed discovery require distinct results.

## 6. Events and operations

An optional subscription receives structured events specific to OD.AI. The host chooses its logger and its filters. The core logs operations covered by the event catalog, with correlation, terminal state, error categories, and observable metrics. The time until the first visible text is distinguished from the first network packet. Prompts, responses, secrets, sensitive URLs, and raw error bodies are excluded.

Client operation remains independent of speed, exceptions, or the absence of the event recipient. The proposed mechanism delivers notifications off the UI thread, bounds its buffer, and exposes potential losses in case of saturation. The lot specifies the measurement of losses and optional asynchronous flushing.

Volatile statistics are viewable by the host on the client before its release. They cover terminal states, cumulative duration, first visible text, and declared tokens with indication of their availability. Collection remains independent of the event delivery mechanism.

Local operations can inventory installed and resident models, download, load, and unload depending on engine capabilities. They are explicitly called and declare possible effects on other consumers. Releasing a client does not change residency. A local cancellation does not prove that a remote operation has stopped.

## 7. Autonomous qualification and distribution

The project's dedicated programs exercise OD.AI contracts, profiles, and provider routes on synthetic data. CLI, WPF, and MAF consumers identify their version and the actually installed packages. Account or administration tests on a real service use a dedicated program and a distinct authorization framework.

The WPF editor exposes authorized providers, models, and applicable options. Tests verify focus, keyboard, validation, errors, and saving on dedicated data. Business interface decisions fall under the consumer's responsibility.

The first distribution scope includes already validated capabilities, lots 015 to 020 under D-006, and the native Claude connector in LOT-021 under D-007. Each added capability has at least one qualified provider path, with an availability matrix, documented limits, and a dedicated example. The choice of .NET abstractions for audio and image is validated for the delivered versions. Image editing, music generation, sound effects, and real-time audio fall under subsequent extensions.

NuGet qualification verifies installation on an isolated feed, dependencies, documented capabilities, footprints, and recovery. A publication and rollback procedure accompanies the candidate. Each consumer project organizes its own adoption and its own delivery.

## 8. Implementation trajectory

| Lot | Expected Result |
| --- | --- |
| [LOT-001](../Specs/001-core-ollama/SPEC-001.md) | .NET 10 Core, Ollama, acquisition, lifecycle, and events. |
| [LOT-002](../Specs/002-openai-providers/SPEC-002.md) | Official OpenAI API and compatible endpoints. |
| [LOT-003](../Specs/003-profiles-wpf/SPEC-003.md) | Persistent profiles and optional WPF editor. |
| [LOT-014](../Specs/014-chatgpt-provider/SPEC-014.md) | Sign in with ChatGPT provider and dedicated test program. |
| [LOT-005](../Specs/005-advanced-profiles-maf/SPEC-005.md) | Advanced profiles and MAF interoperability. |
| [LOT-006](../Specs/006-embeddings/SPEC-006.md) | Embedding generators and contract verifications. |
| [LOT-015](../Specs/015-session-statistics/SPEC-015.md) | Volatile session statistics. |
| [LOT-016](../Specs/016-decisions-system-one/SPEC-016.md) | Decision with Jev and System One. |
| [LOT-017](../Specs/017-reranking/SPEC-017.md) | Reranking. |
| [LOT-018](../Specs/018-speech/SPEC-018.md) | Transcription and speech synthesis. |
| [LOT-019](../Specs/019-image-generation/SPEC-019.md) | Image generation. |
| [LOT-020](../Specs/020-extended-chat/SPEC-020.md) | Structured chat, multimodal inputs, and tool calls. |
| [LOT-021](../Specs/021-claude-provider/SPEC-021.md) | Native Claude connector and capability qualification by model. |
| [LOT-007](../Specs/007-ollama-model-management/SPEC-007.md) | Explicit Ollama model administration. |
| [LOT-008](../Specs/008-lm-studio/SPEC-008.md) | LM Studio compatible and native qualification. |
| [LOT-009](../Specs/009-nuget-release/SPEC-009.md) | Identifiable and distributable NuGet packages after qualification. |

LOT-015 to LOT-020 follow the approved order for the core. LOT-021 follows LOT-020 and precedes the first distribution qualification in LOT-009 according to D-007. Administration lots 007 and 008 constitute a distinct trajectory. Their qualification is required for LOT-009 if their capabilities are included in the candidate.

[STATUS.md](../STATUS.md) defines states, dependencies, and recovery. D-005 preserves historical results and removes adoption lots from the OD.AI trajectory.
