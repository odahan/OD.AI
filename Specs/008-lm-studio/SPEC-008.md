# LOT-008 — LM Studio qualification and native administration

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Qualify the LM Studio compatible OpenAI path and separately expose the actually available native management.

## Context

[Consolidated Specification](../../Docs/OD.AI-Specification-v0.2.md), dedicated use cases, and D-005.

## In scope

- Compatible chat and capabilities useful to the dedicated test consumer.
- Versioned native API for inventory, download, load, unload, and instance status.
- Documented memory/context parameters and proof on the reference engine.

## Out of scope

Parity of all UI and CLI options, LM Studio CLI automation, implicit support for inference extensions, and global scheduling.

## Requirements

### REQ-008-001 — Compatible qualification

Document server, version, authentication, and endpoints actually proven in the compatible path. Verify discovery, input model, full text, and streaming, with explicit states for tools and required formats. Separate generation settings and loading options. Maintain an explicitly authorized destination.

### REQ-008-002 — Versioned native administration

Use native operations of a verified version. Distinguish installed model, downloadable model, and loaded instance when the API provides these states. Expose documented operations and progress, with specific administration rights, explicit authorization, and state re-reading. Unloading aims for the exact instance identity.

### REQ-008-003 — Loading capabilities and memory status

Expose only the parameters effectively accessible for the version and engine, including context length and offload options when verified. Preserve differences between layer offload and KV cache. Document source, measurement instant, behaviors in case of concurrency, and unconfirmed values.

### REQ-008-004 — Refusal and advanced integration

Do not silently substitute an API or an instance. Refuse incompatible operations and requested deactivations by the host. Provide an example of reversible administration and a qualification table usable by the dedicated program.

## Important cases

- Models loaded under different identities and unloading of a specific instance.
- Compatible route available while administration is refused.
- Parameter visible in the native application but absent in the tested API.

## Dependencies

[LOT-002](../002-openai-providers/SPEC-002.md), [LOT-007](../007-ollama-model-management/SPEC-007.md). Leverage the validated results of dependent lots.

Official LM Studio contracts in effect during execution and version chosen by the host, authorized test engine, and described memory environment.

## Known constraints

Apply R-001 to R-007 according to the scope. No capabilities of the actual engine are assumed. Record models, settings, limits, and versions actually evaluated.
