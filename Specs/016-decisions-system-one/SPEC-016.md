# LOT-016 — Decision with Jev and System One

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Expose guided decisions under a common contract and qualify Jev.

## Context

D-006 records this capability in the initial core. The [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md) sets the common contracts.

## In scope

Expose guided decisions under a common contract and qualify Jev. The qualification uses consumers dedicated to OD.AI.

## Out of scope

Orchestration of business decisions, other decision protocols, and calibrated score between providers.

## Requirements

### REQ-016-001 — Access and contract

Acquire a decision capability via an explicit target or a profile. Reuse destination resolution, identifiers, timeouts, diagnostics, and the capability catalog. Qualify Jev via TypeSafe and Ollama's System One compatibility for an explicitly compatible target.

### REQ-016-002 — Results and limits

Accept requests for choices among options, binary responses, and scores. Return a typed result compliant with the request. Make cancellation, invalid response, and unavailable operation observable.

## Important cases

Unknown option in a response, binary decision, score, provider refusal, incompatible endpoint.

## Dependencies

LOT-002. Execute this lot after LOT-015 according to D-006.

## Known constraints

Apply project rules, notably R-008. Identify targets, versions, and evaluated proofs.
