# LOT-019 — Image Generation

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Allow producing an image from a text instruction.

## Context

D-006 records this capability in the initial core. The [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md) sets the common contracts.

## In scope

Allow producing an image from a text instruction. The qualification uses dedicated consumers for OD.AI.

## Out of scope

Retouching, masks, video generation, and chained graphic processing.

## Requirements

### REQ-019-001 — Access and contract

Expose an image generation operation from text with OD.AI targets, profiles, and capabilities. Examine `IImageGenerator` before fixing the public contract. Qualify at least one provider.

### REQ-019-002 — Results and limits

Expose an image result consumable by the host with its format. Document the supported size and format options, their validation, data lifetime, and cancellation.

## Important cases

A successful generation, an incompatible option, an invalid result, a cancellation.

## Dependencies

LOT-002 for integration reference. Execute this lot after LOT-018 according to D-006.

## Known constraints

Apply the project rules, notably R-008. Identify the targets, versions, and evaluated proofs.
