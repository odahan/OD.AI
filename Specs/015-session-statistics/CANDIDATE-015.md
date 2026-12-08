# Local candidate of LOT-015

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified Result

The [local stream](../../artifacts/lot-015/feed) contains the `OD.AI` and `OD.AI.Wpf` packages in version `0.4.0-preview.5`. The [SHA-256 manifest](../../artifacts/lot-015/manifest-sha256.txt) identifies the packages and the probe. The OD.AI binary used by the probe is identical to the one from NuGet.

## Contract Exercised

- **REQ-015-001.** The host consults `client.GetService<ChatSessionStatistics>()!.GetSnapshot()` after its calls and before releasing the client. Two clients of the same profile have independent counters. Snapshots remain consistent during concurrent calls and collection works without event subscription.
- **REQ-015-002.** The report distinguishes completed, failed, canceled, or interrupted calls by the stop of enumeration. It accumulates durations and measures the delay to the first text for completed or interrupted streams. Input, output, and total tokens have independent coverage. A null value indicates the absence of data and a zero provided by the engine is counted.

Ollama provides counters when they appear in the response. The official OpenAI transport requests usage in streaming. The compatible transport collects what the server returns in the existing request format. The per-account ChatGPT transport reads usage if it appears in the end event. An interrupted stream may end before the counters are received. [Package Contract](../../src/OD.AI/Package.md) · [OpenAI Chat Completions API](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create).

## Autonomous qualification

The Release compilation succeeded without errors or warnings. The 108 tests (104 core and 4 WPF) and the six probe paths passed. The probe uses simulated provider responses. [Sources](../../tests/OD.AI.SessionProbe/Program.cs) · [Compilation](../../artifacts/lot-015/build.txt) · [Tests](../../artifacts/lot-015/test.txt) · [Probe Result](../../artifacts/lot-015/probe.txt).

To examine the delivered path, run `dotnet artifacts/lot-015/session-probe/OD.AI.SessionProbe.dll` from the root. The [historical usage scenario](../../Docs/UsageScenarios.md#uc-08--read-client-statistics-before-its-release) records the design intent. The [runnable session statistics example](../../samples/Chat.SessionStatistics/README.md) shows the released API. Human validation G-015-002 concerns this candidate and the clarity of its path and limits.
