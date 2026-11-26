# LOT-017 — Reranking

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Allow reordering of candidate documents according to a request.

## Context

D-006 includes this capability in the initial core. The [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md) sets the common contracts.

## In scope

Allow reordering of candidate documents according to a request. The qualification uses consumers dedicated to OD.AI.

## Out of scope

Candidate search, indexing, vector storage, and score merging from multiple providers.

## Requirements

### REQ-017-001 — Access and contract

Expose a dedicated contract that accepts a request, candidate documents associated with their identifiers, and an optional result limit. Reuse common targets, profiles, and diagnostics. Qualify at least one reranking provider.

### REQ-017-002 — Results and limits

Return the identifiers, order, and observed scores. Document the provider's limits and make validation, cancellation, and protocol errors observable.

## Important cases

Subset of candidates, repeated or unknown identifiers, invalid limit, empty list, and cancellation.

## Dependencies

LOT-006 for integration reference. Run this lot after LOT-016 according to D-006.

## Known constraints

Apply project rules, specifically R-008. Identify the targets, versions, and evaluated evidence.
