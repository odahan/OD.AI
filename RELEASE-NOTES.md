# OD.AI 1.0.4

- Preserve Ollama reasoning in `TextReasoningContent` and report 64-bit token counts. Reject unsupported Ollama tool settings and Claude embedding targets before sending a request.
- Preserve the last SSE event when a provider omits the final blank line, forward finish-reason-only updates, and accept empty OpenAI streaming heartbeats.
- Reuse the OpenAI SDK pipeline while resolving each request's key independently. Share the ChatGPT model catalogue across clients for up to five minutes and refresh it on explicit discovery.
- Bound provider HTTP response bodies to 64 MiB by default, with a context option for JSON, SSE, image, and audio workloads.
- Require explicit provider and authentication fields in saved profiles. Reject malformed OAuth loopback callbacks and avoid nested vault leases during ChatGPT sign-in.
- Centralize provider capability checks, honor precancellation before scheduling work, and report invalid inputs consistently. The WPF editor presents authentication choices for the selected provider.
- Add Windows Release CI, warnings-as-errors, shared package versions, and published code coverage reports. Replace the duplicated HTML guide with an index to the package guides.
- OD.AI.Wpf 1.0.4 depends on OD.AI 1.0.4.

# OD.AI 1.0.3

- Ollama administration accepts installed Hugging Face model references for inspection, load, and unload. Pull continues to use the default Ollama registry.
- The public `OllamaGenerationMetrics` API exposes Ollama durations and token counts per response, including the last update in a stream.
- OD.AI.Wpf 1.0.3 depends on OD.AI 1.0.3.

# OD.AI 1.0.2

- ChatGPT account catalogue and inference requests now clear the saved credentials when OpenAI rejects the matching session with HTTP 401 or 403. The registration remains available for signing in again.
- A late rejection preserves a newer access token. Explicit plan eligibility and unsupported-route errors, usage limits, and temporary service failures preserve the session.
- OD.AI.Wpf 1.0.2 depends on OD.AI 1.0.2.

# OD.AI 1.0.1

This patch releases the same application behavior with strengthened qualification.

- Added Claude regression tests for rate limiting, service unavailability, billing errors, and ambiguous streaming termination.
- Verified fragmented UTF-8 over TCP and WPF connection errors and discovery cancellation during modal close.
- The same runtime code passed the Linux package replay and a live local Ollama streaming probe during V100 qualification. Cloud-provider failure scenarios use fixtures.

Download both packages from the GitHub release. See the [developer guide](Docs/DeveloperGuide.html) and [license](LICENSE).
# OD.AI 1.0.0

OD.AI 1.0.0 is the first stable release of the .NET 10 library and its optional Windows WPF profile editor.

- **OD.AI** provides standard `IChatClient` integration, streaming, diagnostics, reusable profiles, structured outputs, multimodal inputs, and tool calls. It also includes embeddings, guided decisions, reranking, speech, image generation, and local model administration.
- **OD.AI.Wpf** provides a profile editor with connection testing, model discovery, and profile storage.
- The [developer guide for V100](https://github.com/odahan/OD.AI/blob/V100/Docs/DeveloperGuide.html) opens in English and can switch to French. The [sample catalog](samples/README.md) links to 60 runnable projects.

Capabilities depend on the selected provider and model. The [package guide](src/OD.AI/Package.md) describes the supported targets. Sign in with ChatGPT requires an independently eligible host and its own registration.

The [noncommercial license](LICENSE) permits free noncommercial use. Commercial use requires prior written permission from the author.
