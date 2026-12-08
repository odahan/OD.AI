# Findings — LOT-023

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-023-001 — Noncommercial source license

Status: RESOLVED LOCALLY  
Found at: Release preparation.  
Finding: The owner's commercial-use restriction makes the distribution source-available. The Sign in with ChatGPT host eligibility check remains applicable.  
Destinations: Local. [License](../../LICENSE) · [Decision](../../LEDGER.md#d-009--prepare-the-100-release).

## F-023-002 — Claude embedding targets accepted

Status: RESOLVED LOCALLY

Found at: External code audit, 2026-12-08.

Finding: Embedding capability assessment passed Claude targets into chat target resolution, and generator acquisition could select the generic embeddings route. Both entry points now reject Claude before resolving the target.

Evidence: The two regression cases failed on the original code. After the fix, `dotnet test OD.AI.slnx -m:1 --no-restore` passed 244 core tests and seven WPF tests. [Regression tests](../../tests/OD.AI.Tests/EmbeddingTests.cs).

## F-023-003 — Ollama reasoning omitted from chat responses

Status: RESOLVED LOCALLY

Found at: External code audit, 2026-12-08.

Finding: The Ollama transport omitted `message.thinking` from chat updates. It now exposes nonempty reasoning as `TextReasoningContent` in complete and streaming responses and continues to expose answer text as `TextContent`.

Evidence: Both regression cases failed before the fix. After the fix, `dotnet test OD.AI.slnx -m:1 --no-restore` passed 246 core tests and seven WPF tests. [Regression tests](../../tests/OD.AI.Tests/ConnectionTests.cs).

## F-023-004 — Final SSE event discarded at end of stream

Status: RESOLVED LOCALLY

Found at: External code audit, 2026-12-08.

Finding: The shared SSE reader could discard a final event when the server omitted the terminating blank line. The reader now yields pending data at end of stream. OpenAI, Claude, and ChatGPT account transports still check for their respective completion signals.

Evidence: The compatible OpenAI fixtures with zero or one final newline failed before the fix. All three newline variants pass after the fix. The solution test run with `dotnet test OD.AI.slnx -m:1 --no-restore` passed 248 core tests and seven WPF tests. [Regression tests](../../tests/OD.AI.Tests/OpenAiStreamingTests.cs).

## F-023-005 — Finish reason lost from content-free chat updates

Status: RESOLVED LOCALLY

Found at: External code audit, 2026-12-08.

Finding: The shared chat client filtered out updates that carried a finish reason without content. It now forwards these updates so the assembled response retains the finish reason.

Evidence: The dedicated OpenAI-compatible test returned a null finish reason before the fix and `Stop` afterward. The solution test run with `dotnet test OD.AI.slnx -m:1 --no-restore` passed 249 core tests and seven WPF tests. [Regression test](../../tests/OD.AI.Tests/OpenAiStreamingTests.cs).

## F-023-006 — Precancelled provider operations entered scheduled delegates

Status: RESOLVED LOCALLY

Found at: External code audit, 2026-12-08.

Finding: Context operations, provider HTTP operations, and embedding generation passed cancellation into their delegates only. Each now also passes the caller token to `Task.Run` so precancelled calls skip the delegate and emit no operation events.

Evidence: All three regression cases observed operation events before the fix. After the fix, they returned cancelled tasks with no operation events or HTTP requests. The solution test run with `dotnet test OD.AI.slnx -m:1 --no-restore` passed 252 core tests and seven WPF tests. [Regression tests](../../tests/OD.AI.Tests/FailureEventTests.cs).

## F-023-007 — Profile, account, compatibility, and response-size audit

Found at: External code audit, 2026-12-08.

| Audit point | Disposition |
| --- | --- |
| P-01 | The JSON store requires explicit provider and authentication fields. |
| P-02 | Sign-in releases the host identity lease before acquiring the account lease. |
| P-03 | The loopback listener returns HTTP 400 for malformed callback URIs and continues waiting for a valid callback. |
| P-04 | Streaming OpenAI responses accept empty choice arrays as heartbeats. Complete responses still require a choice. |
| P-05 | ChatGPT accepts trailing whitespace differences between the deltas and final text. Complete calls use the final text, and streaming calls retain the text already delivered. |
| P-06 | The existing capability and eligibility semantics are documented and covered by tests. |
| P-07 | The WPF editor exposes only the authentication modes supported by the selected provider. |
| P-08 | Provider HTTP responses have a 64 MiB default size limit, configurable per context. The limit covers bodies with and without a declared length. |

Evidence: The solution test run with `dotnet test OD.AI.slnx -m:1 --no-restore` passed 262 core tests and ten WPF tests. Account and provider responses were simulated.

P-08 follow-up: HTTP response size regression coverage now exercises SSE, JSON embeddings, binary audio, and base64 images in JSON. The audio, embedding, and image cases exercise the exact limit and one byte over it without a declared length. The solution test run passed 271 core tests and ten WPF tests.

## F-023-008 — P-09 option validation, usage counts, and documentation

Found at: External code audit, 2026-12-08.

Finding: Ollama now preserves nonnegative 64-bit counts in public usage and generation metrics. The aggregate is absent if it exceeds the range of a signed 64-bit integer. OllamaSharp's raw 32-bit properties retain the default value for counts outside their range. Ollama rejects an explicit tool mode or enabled multiple tool calls. Missing embedding targets now return `InvalidConfiguration`, and the target XML documentation includes the account session mode.

Anthropic confirms that Messages API version `2026-10-21` rejects all three sampling parameters, including their former default values. The package guide now links directly to the version-specific explanation. [Anthropic migration guide](https://platform.claude.com/docs/en/api/migration-2026-10-21#sampling-parameters-are-removed).

Evidence: The solution test run with `dotnet test OD.AI.slnx -m:1 --no-restore` passed 267 core tests and ten WPF tests.

## F-023-009 — Central provider capability matrix

Finding: Route support was defined separately in capability queries and client factories. The [provider capability matrix](../../src/OD.AI/ProviderCapabilities.cs) now supplies both paths for chat, embeddings, decisions, reranking, speech, image generation, and native administration.

The matrix preserves unprobed routes as `Unknown`, including chat and embeddings on OpenAI-compatible endpoints and System One on Ollama. Model-specific chat checks and account eligibility still apply. LM Studio administration requires its explicit native API base.

Evidence: The solution test run with `dotnet test OD.AI.slnx -m:1 --no-restore` passed 267 core tests and ten WPF tests.

## F-023-010 — Repeated ChatGPT account catalogue requests

Finding: Each inference previously fetched the account model catalogue. Inference now shares successful catalogues for up to five minutes within the same context, account registration, and access token. Explicit discovery and connection tests still refresh the catalogue from the provider. The cache stores a token fingerprint and is cleared when the registration signs in or loses its credentials.

Evidence: Synthetic tests cover reuse across clients, a concurrent cold lookup, explicit refresh, registration isolation, and access token rotation. The solution test run passed 273 core tests and ten WPF tests. The solution build passed with zero warnings and the session and account probes passed all 14 checks.

## F-023-011 — Repeated OpenAI SDK client construction

Finding: The OpenAI transport now constructs a single SDK pipeline and keeps its chat and model catalogue clients for the transport lifetime. The SDK authentication policy resolves a key asynchronously for each authenticated request and writes it to that request only.

Evidence: A synthetic test overlaps two calls on the same client and checks that each sends its own resolved key. The solution test run passed 274 core tests and ten WPF tests.

## F-023-012 — B-05 cancellation scheduling and input validation

Finding: All operation-level `Task.Run` calls with a caller cancellation token already pass it to the scheduler. Disposal and the diagnostic event worker are governed by their own lifetimes.

Explicit invalid argument checks in the core and WPF editor now report `OdAiException` with `InvalidConfiguration`. This includes null request inputs, invalid profile-store paths, and invalid context or editor options.

Evidence: The solution test run passed 277 core tests and ten WPF tests. The core tests verify that rejected request inputs leave the provider transport idle.

## F-023-013 — Audit regression coverage and private HTTP pinning

Finding: Private HTTP hostname tests now cover the two required opt-ins, anonymous access, a real connection to the checked loopback address, and rejection of empty or mixed address sets before connecting. DNS lookups use synthetic answers in these tests. Dedicated OpenAI fixtures cover empty-choice heartbeats with absent or null usage and reject the same body outside streaming.

Evidence: The suite also covers Ollama reasoning, finish-reason-only updates, a final SSE frame without a blank line, Claude embeddings rejection, incomplete profile records, and malformed loopback callbacks. The solution test run passed 286 core tests and ten WPF tests.

## F-023-014 — Build and documentation tooling

Finding: Windows CI now builds the Release solution with the .NET 10 analyzer baseline and treats warnings as errors. All package dependency versions are defined in the root `Directory.Packages.props`. The two distributable projects use one release version from `Directory.Build.props`.

The developer guide index links to the package Markdown guides. The bilingual guide remains available in the V100 tag.

Evidence: The equivalent local Release build completed with zero warnings and zero errors, and all 296 tests passed. Both locally generated NuGet manifests used 1.0.3. The WPF manifest required core 1.0.3. The guide index local links and tagged guide were verified.

## F-023-015 — Reproducible code coverage in Windows CI

Finding: Coverlet collects coverage from both VSTest projects in the existing Release test run. The shared run settings select the two production assemblies and exclude generated `.g.cs` and `.g.i.cs` files. ReportGenerator merges the results and produces HTML, Cobertura XML, and a text summary. The workflow verifies that both assemblies are present and uploads the report without a minimum coverage threshold.

Evidence: The equivalent local Release build had zero warnings and errors, and all 296 tests passed. The merged report measured 91.1% line coverage and 74.9% branch coverage. [Local HTML report](../../artifacts/coverage/ci-check-20261208-223003/report/index.html).

Follow-up: Added 19 cases covering Claude streaming and structured output, ChatGPT sign-out when remote revocation is unavailable, LM Studio load constraints and observation failures, and WPF profile isolation. The same Release coverage workflow passed all 315 tests. Covered lines increased from 3,588 to 3,610 of 3,937, and covered branches increased from 2,663 to 2,693 of 3,555. [Updated coverage report](../../artifacts/coverage/improvement-20261208-223427/report/index.html).
