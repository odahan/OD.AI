# Distribution candidate of LOT-009

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Scope and provenance

The candidate gathers `OD.AI` and `OD.AI.Wpf` in version `0.4.0-preview.11`. The isolated stream takes the exact archives of LOT-021. It also keeps `0.4.0-preview.10` from LOT-020 for rollback verification. The scope covers the core described below. The administration of Ollama and LM Studio models falls under LOT-007 and LOT-008. [Test stream](../../artifacts/lot-009/feed) · [Candidate provenance](../021-claude-provider/CANDIDATE-021.md) · [Return point provenance](../020-extended-chat/CANDIDATE-020.md)

| Package | Package target | Declared direct dependencies |
| --- | --- | --- |
| OD.AI | `net10.0` | Microsoft.Extensions.AI.Abstractions ≥ 10.8.3, OllamaSharp ≥ 5.4.30, OpenAI ≥ 2.12.0 |
| OD.AI.Wpf | `net10.0-windows7.0`, .NET 10 Desktop Runtime | OD.AI ≥ 0.4.0-preview.11, CommunityToolkit.Mvvm ≥ 8.4.2 |

NuGet metadata declares open lower bounds. To reproduce the qualification, consumers request the exact version of the OD.AI packages and use the locked graphs produced by the restoration. The minimal CLI resolves Microsoft.Extensions.AI.Abstractions 10.8.3 and the consumer with Microsoft Agent Framework resolves 10.10.0. The core package loads without WPF runtime or reference to MAF. Windows must be compatible with the .NET 10 desktop runtime. The TFM platform value does not constitute a qualification of an older Windows. [Minimal CLI Graph](../../artifacts/lot-009/reports/core-graph.txt) · [Consumer Graphs](../../artifacts/lot-009/reports/installed-graphs.txt)

## Qualification Results

- The CLI and WPF consumers were compiled with dependencies restored from the isolated feed. The DLLs used correspond to the feed archives. The qualification solution restores in locked mode. [Minimal CLI](../../artifacts/lot-009/reports/core-run.txt) · [DLL Identities](../../artifacts/lot-009/reports/installed-identities.txt) · [Locked Restoration](../../artifacts/lot-009/reports/installed-locked-restore.txt)
- The 197 tests and 81 paths of the ten probes succeeded from the installed packages. The 12 example sections were found in the guide included in the package. [Tests](../../artifacts/lot-009/reports/installed-tests.txt) · [Coverage Check](../../artifacts/lot-009/reports/coverage.txt)
- The installation of `0.4.0-preview.10`, the upgrade to `0.4.0-preview.11`, and the rollback to `0.4.0-preview.10` preserved the settings, revisions, and bytes of the file for both synthetic profiles. Client acquisition from these profiles succeeded at each step. [Installation](../../artifacts/lot-009/reports/initialize-run.txt) · [Upgrade](../../artifacts/lot-009/reports/upgrade-run.txt) · [Rollback](../../artifacts/lot-009/reports/rollback-run.txt) · [Profile Fingerprints](../../artifacts/lot-009/reports/profile-hashes.txt)

The 108 manifest fingerprints were verified. [SHA-256 Manifest](../../artifacts/lot-009/manifest-sha256.txt)

## Version Notes

- Unified access to Ollama, OpenAI, and compatible endpoints, to Sign in with ChatGPT, and to the native Claude API. Explicit profiles, catalog, and diagnostics without content, with an optional WPF editor.
- Embeddings, session statistics, guided decisions, reranking, transcription, synthesis, and image generation.
- Validated JSON outputs, PNG, JPEG, and PDF attachments, and function exchanges under host control, according to the qualified targets.

## Qualified Capabilities Matrix

Vendor tests use synthetic data and simulated transports. Actual access to models and accounts depends on the host. The examples below are part of the guide included in `OD.AI`.

| Capability | Target and limits | Example and proof |
| --- | --- | --- |
| Text chat, stream, catalog, and profiles | Native Ollama, official OpenAI, and explicitly configured compatible endpoint. The presence of a compatible catalog and options per model depend on the target. | [Acquisition Example](../../src/OD.AI/Package.md#acquire-a-client) · [OpenAI Guide](../../src/OD.AI/Package.md#openai-api-and-compatible-services) · [Installed Suite](../../artifacts/lot-009/reports/installed-tests.txt) |
| Sign in with ChatGPT | Eligible host with explicit registration. Simulated sign-in, renewal, list, response, and sign-out. | [Example](../../src/OD.AI/Package.md#sign-in-with-chatgpt) · [Probe](../../artifacts/lot-009/reports/OD.AI.AccountProbe.txt) |
| Profiles, WPF and MAF | Explicit aliases and revisions. Windows profile editor and acquisition by `IChatClient` with MAF 1.22.0. | [Example](../../src/OD.AI/Package.md#explicit-persistent-profiles) · [Probe](../../artifacts/lot-009/reports/OD.AI.MafProbe.txt) |
| Embeddings | Ollama, official OpenAI, and explicitly configured compatible route. Dimension depends on the model and target. | [Example](../../src/OD.AI/Package.md#text-embeddings) · [Probe](../../artifacts/lot-009/reports/OD.AI.EmbeddingProbe.txt) |
| Statistics | Volatile measurements per client. Tokens depend on counters transmitted by the provider. | [Example](../../src/OD.AI/Package.md#chat-session-statistics) · [Probe](../../artifacts/lot-009/reports/OD.AI.SessionProbe.txt) |
| Guided Decisions | TypeSafe Jev `jev-latest` and Ollama System One `nimble`. Choice, binary response, and score. | [Example](../../src/OD.AI/Package.md#guided-decisions) · [Probe](../../artifacts/lot-009/reports/OD.AI.DecisionProbe.txt) |
| Reranking | Cohere Rerank v2 `rerank-v5.0-fast`, text documents and matching by identifiers. | [Example](../../src/OD.AI/Package.md#document-reranking) · [Probe](../../artifacts/lot-009/reports/OD.AI.RerankProbe.txt) |
| Transcription | ElevenLabs `scribe_v3` with a WAV input. | [Example](../../src/OD.AI/Package.md#speech-transcription-and-synthesis) · [Probe](../../artifacts/lot-009/reports/OD.AI.SpeechProbe.txt) |
| Synthesis | ElevenLabs `eleven_multilingual_v2` with explicit voice and MP3 result. | [Example](../../src/OD.AI/Package.md#speech-transcription-and-synthesis) · [Probe](../../artifacts/lot-009/reports/OD.AI.SpeechProbe.txt) |
| Image Generation | OpenAI Images `gpt-image-2.6-flare`, one image per request, PNG, JPEG or WebP, three standard sizes. | [Example](../../src/OD.AI/Package.md#image-generation) · [Probe](../../artifacts/lot-009/reports/OD.AI.ImageProbe.txt) |
| Structured Outputs | OpenAI Chat Completions `gpt-5.4-mini-2026-03-17`. Complete response and JSON Schema subset validated locally. | [Example](../../src/OD.AI/Package.md#extended-chat) · [Probe](../../artifacts/lot-009/reports/OD.AI.ExtendedChatProbe.txt) |
| Multimodal Inputs | Same OpenAI target with PNG, JPEG, and PDF data embedded in the user message. | [Example](../../src/OD.AI/Package.md#extended-chat) · [Probe](../../artifacts/lot-009/reports/OD.AI.ExtendedChatProbe.txt) |
| Function Calls | Same OpenAI target with complete responses. The host receives the calls, decides on their execution, and provides the results. | [Example](../../src/OD.AI/Package.md#extended-chat) · [Probe](../../artifacts/lot-009/reports/OD.AI.ExtendedChatProbe.txt) |
| Native Claude | Anthropic API `2026-10-21`, Sonnet 5.5 and Haiku 5.5. Paginated catalog, full text and text stream, validated JSON, PNG, JPEG, PDF and function exchanges with signed block return. | [Example](../../src/OD.AI/Package.md#native-claude) · [Probe](../../artifacts/lot-009/reports/OD.AI.ClaudeProbe.txt) · [Origin Qualification](../021-claude-provider/CANDIDATE-021.md) |

## Installation and Retrieval

To reproduce the proofs from the OD.AI root, use a new output directory. The script uses the SDK provided by `global.json`, the archives of the two original candidates, and the dependency packages present in the project's restoration cache. It prepares two local sources, reserves a cache for each consumer, and logs the DLL identities. The complete scenario requires Windows and the .NET 10 desktop runtime. The script disables NuGet audit for offline restoration. [Qualification Script](../../tests/OD.AI.PackageQualification/Qualify.ps1) · [NuGet Restoration](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-restore)

```powershell
$output = 'artifacts/lot-009-replay'
& tests/OD.AI.PackageQualification/Qualify.ps1 -Step Prepare -OutputDirectory $output
& tests/OD.AI.PackageQualification/Qualify.ps1 -Step Core -OutputDirectory $output
& tests/OD.AI.PackageQualification/Qualify.ps1 -Step Installed -OutputDirectory $output
& tests/OD.AI.PackageQualification/Qualify.ps1 -Step Lifecycle -OutputDirectory $output
& tests/OD.AI.PackageQualification/Qualify.ps1 -Step Record -OutputDirectory $output
```

To install the candidate from the test feed into another project, use its NuGet configuration and an exact `OD.AI` reference in version `[0.4.0-preview.11]`. A WPF host also references `OD.AI.Wpf` at the same version and enables `UseWPF`. Restoration with `--use-lock-file` fixes the consumer graph. Subsequent restorations can use `--locked-mode`. [Feed Configuration](../../artifacts/lot-009/NuGet.Config) · [References and Locking](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files)

Both versions use the JSON 1 profile schema. The return path preserves the Ollama and OpenAI profiles created with `0.4.0-preview.10`. Before upgrading with new Claude targets, keep a copy of the profile file and both versions of the packages. To revert to `0.4.0-preview.10`, restore both exact references and the corresponding lock, then restore the previous copy if the file contains Claude profiles. The reader of the previous version does not know the `Claude` enumeration value. [Profile Path Source](../../tests/OD.AI.PackageQualification/ProfileLifecycle.cs)

## Distribution

The archives of this feed are intended for local qualification. Public distribution requires a separate decision on the version, destination feed, and publication identity. After this authorization, use the approved archives, retrieve both identities from the feed into a new cache, verify their contents and dependencies, and run at least the CLI and WPF consumers from the retrieved packages. Log the provenance, results, and rollback procedure. The archives may contain signatures added by the feed, hence the verification of package content in addition to their fingerprints.
