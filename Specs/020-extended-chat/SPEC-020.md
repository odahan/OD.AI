# LOT-020 — Structured chat, multimodal inputs and tool calls

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Make common chat uses beyond text accessible.

## Context

D-006 includes this capability in the initial core. The [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md) sets the common contracts.

## In scope

Make common chat uses beyond text accessible. Qualification uses consumers dedicated to OD.AI.

## Out of scope

Tool execution and orchestration, document management and exhaustive format support.

## Requirements

### REQ-020-001 — Access and contract

Expose structured output with schema and validation as well as image and document analysis in declared compatible formats. Qualify at least one path per capability and make unsupported formats or options observable.

### REQ-020-002 — Results and limits

Transmit tool definitions and return their calls in .NET chat contracts. The host controls their execution and the results it transmits. Preserve existing text chat and publish capabilities by target.

## Important cases

JSON out of schema, image and document with declared format, refused format, tool call followed by a result provided by the host.

## Dependencies

LOT-002, LOT-005 and LOT-016 to distinguish contracts. Execute this lot after LOT-019 according to D-006.

## Known constraints

Apply project rules, notably R-008. Identify targets, versions and evaluated proofs.
