# LOT-007 — Ollama Model Administration

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Expose explicit Ollama operations to inspect and manage models, with protections adapted to a shared engine.

## Context

[Consolidated Specification](../../Docs/OD.AI-Specification-v0.2.md), dedicated use cases, and D-005.

## In scope

- Installed/resident inventory, inspection, tracked download, loading, and unloading.
- Host authorization, distinction between engine state and client lifetime.
- Test on wrappers then authorized engine in a distinct framework.

## Out of scope

Automatic installation or repair of Ollama, global GPU placement, LM Studio management, implicit preheating, and weight removal.

## Requirements

### REQ-007-001 — Inventory and provenance

Distinguish installed and resident models. Return useful identity, digest when available, size, context, memory, and available expiration with timestamp and provenance. Preserve unknown and absent states and avoid presenting an estimate as a guarantee.

### REQ-007-002 — Operations and authorization

Expose distinct pull, loading, and unloading capabilities, with explicit authorization, destination, and model verified before access. Indicate progress when exposed, contention, refused operation, and distinct wait stop from a confirmed engine stop. Attest the state after the operation as far as the contract allows.

### REQ-007-003 — Shared engine and isolation

The release of an IChatClient and a profile change do not alter residency. Allow the host to refuse an operation if the model is in use or protected. Do not promise global isolation if the engine cannot protect other consumers, and expose this state before modification.

### REQ-007-004 — Parameters and integration

Distinguish generation and loading parameters. Define the semantics of context and retention parameters tested on the retained version. Document the configuration for advanced hosts and observability without secrets or prompts.

## Important cases

- Model installed but non-resident, capacity unavailable, different identity.
- Download interrupted locally, but preparation potentially continued on the engine side.
- Shared model protected by the host, unloading refused, no effect upon client release.

## Dependencies

[LOT-001](../001-core-ollama/SPEC-001.md), [LOT-005](../005-advanced-profiles-maf/SPEC-005.md), [LOT-006](../006-embeddings/SPEC-006.md). Leverage the validated results of dependent lots.

Ollama contracts and retained versions, model and environment explicitly consented for any real manipulation. Provide a proof of simulation independent of the engine.

## Known constraints

Apply R-001 to R-007 according to the scope. Administrative operations are opt-in and separated from normal chat. The competition, residency, and business security policies of the hosts are not automatically delegated to the core.
