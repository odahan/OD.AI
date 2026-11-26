# LOT-006 — Embedding Generators

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Expose a standard text embedding generator, qualified by fixtures and a consumer dedicated to OD.AI.

## Context

The [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md), [use cases](../../Docs/UsageScenarios.md), and D-005 define the context.

## In scope

- Acquire `IEmbeddingGenerator<string, Embedding<float>>` for Ollama and OpenAI paths whose support is qualified. Capture target, model, and options and expose capabilities independently of the chat.
- Preserve the order and cardinality of the lots. Define dimensions, invalid inputs, and inconsistent results. Propagate cancellation and failure categories with stripped diagnostics.
- Verify two independent targets and make model or dimension differences visible on synthetic inputs.

## Out of scope

Modification and validation of existing applications.

## Requirements

### REQ-006-001

Acquire `IEmbeddingGenerator<string, Embedding<float>>` for Ollama and OpenAI paths whose support is qualified. Capture target, model, and options and expose capabilities independently of the chat.

### REQ-006-002

Preserve the order and cardinality of the lots. Define dimensions, invalid inputs, and inconsistent results. Propagate cancellation and failure categories with stripped diagnostics.

### REQ-006-003

Verify two independent targets and make model or dimension differences visible on synthetic inputs.

## Important cases

- Exercise dummy Ollama and OpenAI transports, lots, and invalid responses.
- Execute an OD.AI program with two targets and compare the observed signatures and dimensions.

## Dependencies

LOT-002. Reuse the profile and ownership contracts of LOT-003 and LOT-005 according to their applicability.

## Known constraints

Apply R-001 to R-008 according to the scope. Identify the program and the evaluated candidate.
