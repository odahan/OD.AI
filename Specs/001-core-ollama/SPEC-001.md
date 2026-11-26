# LOT-001 — OD.AI Core and Ollama

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Deliver a consumable .NET 10 core from a test package providing, in one asynchronous instruction, a `IChatClient` for an explicit Ollama target. Test the direct and in-memory paths, integration with standard abstractions, operation off the UI thread, and base events.

## Context

Business and product sources in the [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md). The [approved use cases](../../Docs/UsageScenarios.md) UC-01, UC-02, UC-03, UC-05, and UC-06 serve as reference. Audit sources TA-01, TA-05, MLA-01, MLA-02, and MLA-03 in the [inventory](../../../OD.AI-SAW-archive-2026-11-25/Docs/ExistingImplementations.md).

## In scope

- OD.AI library and test package, independent demonstration consumer.
- Target, options, acquisition by value or memory alias with context-specific register and native Ollama adapter.
- Full chat, streaming, reachability, catalog, cancellation, lifetime, and associated diagnostics.
- Proof of standard interoperability and MAF by a test consumer.

## Out of scope

Persistent storage and migrations, production WPF, OpenAI API and compatible, Sign in with ChatGPT, LM Studio, embeddings, administration operations changing residency, and integration into driver repositories. The gates of this lot run without a real engine.

## Requirements

### REQ-001-001 — Minimal consumer

The OD.AI package must allow a .NET 10 consumer using Microsoft.Extensions.AI types to acquire and own a `IChatClient` in a single asynchronous C# instruction. With an anonymous local Ollama target, only the provider and the model must be provided, in addition to an optional cancellation token. The path requires no DI, no store, and no profile identifier. It creates no files. Acquisition launches no network access or operation modifying the engine. The core package graph includes neither MAF nor WPF.

### REQ-001-002 — Ollama adapter and explicit target

Use a single native Ollama adapter for loopback and network addresses. The local default resolves the Ollama loopback endpoint. A network target must be explicitly provided and validated, and private HTTP without a secret requires explicit host permission. An unauthorized URI is rejected before access. Reachability, listing, and generation are distinct and cancellable operations. The catalog must distinguish between a successful empty response and a failure. No call silently changes destination, model, or provider.

### REQ-001-003 — In-memory acquisition and isolated options

A context can register a memory alias and use it to acquire a new client. A missing alias yields an explicit error, without access to a store. Independent acquisitions set connection, model, and profile options. A value change for an alias applies to the next acquisition. For each supported field, the request takes precedence over the target, then the engine retains its default values. A zero or a true value is transmitted, and a missing value remains omitted.

### REQ-001-004 — Asynchronous execution and concurrency

OD.AI operations and the work of validation, memory resolution, transport, notification, and end-of-use must run off the main thread. No synchronous wait for the network, a result, or a hook is permitted on the calling thread. Several independent requests can proceed concurrently, with isolated targets, options, cancellations, and events. Propagate the cancellation token to operations and streams.

### REQ-001-005 — Lifecycle and inference results

Return a complete response or stream updates according to the standard contract. The owner releases the client after the request or MAF execution, including streams. The release is idempotent and triggers effective cleanup without I/O on the calling thread. The lot must offer a testable asynchronous way to wait for this cleanup if the consumer requires it. Separately identify the canceled request, the timeout, the remote error, and the incomplete stream. A stream stopped by failure remains partial and triggers no second generation. The release results in no residency operation.

### REQ-001-006 — Optional observability

A host must be able to receive structured lot events via an optional hook, including resolution, reachability, discovery, inference start and end, first visible text if it exists, cancellation, delay, error, and release. Events are correlated to their operation. Do not emit prompts, responses, secrets, sensitive URLs, or raw error bodies. A slow, blocked, or faulty hook does not affect the inference outcome. A saturation must bound the memory cost and make losses observable by the host.

## Important cases

- A CLI creates the client in the same instruction as its `using` and uses the exact designated model.
- Two streams originating from the same configuration do not share their cancellation or their mutable options. Changing an alias during a stream preserves the target of that stream.
- A metadata packet alone may arrive before the first visible text. A stream may fail after a fragment is delivered.
- The call from a UI scenario allows the dispatcher to progress with a blocked transport under test control.
- The same acquisition mechanism provides a client used directly or by a simple test MAF agent.

## Dependencies

.NET 10 SDK, Microsoft.Extensions.AI and OllamaSharp. The two audited drivers declare OllamaSharp 5.4.30 and Microsoft.Extensions.AI.OpenAI 10.8.3 integrations. Use this information to choose and freeze a compatible combination. Record the effectively resolved versions in the result. MAF belongs solely to the proof consumer. A duplicate server or transport allows autonomous execution of the gates.

## Known constraints

Apply R-001 to R-007. The signatures of [UsageScenarios.md](../../Docs/UsageScenarios.md) are the ergonomics benchmarks. The cleanup wait mechanism, final ownership of transports, and the precise event catalog remain choices to be demonstrated in the lot. A test with the actual MAF versions of both hosts remains distinct from their migration.
