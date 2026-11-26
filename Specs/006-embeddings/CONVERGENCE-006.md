# Convergence — LOT-006

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-25T23:24:04  
Closed by: Olivier (owner of OD.AI)  
Decision: Acceptance of convergence in the chat of November 25, 2026.  
Convergence: TOTAL

## Result obtained

OD.AI `0.4.0-preview.4` exposes a standard text generator for Ollama, the OpenAI API, and compatible endpoints that implement the embeddings route. The [local candidate](CANDIDATE-006.md) and the autonomous probe are identified in the [manifest](../../artifacts/lot-006/manifest-sha256.txt).

## Differences from active requirements

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-006-001 | Asynchronous acquisition of `IEmbeddingGenerator<string, Embedding<float>>`, explicit target, and differences between chat capability and embeddings capability. G-006-001. |
| REQ-006-002 | Cardinality, order, dimensions, and coordinate validity are verified before lot restitution. Errors, cancellation, and expiration are classified and diagnostics are purged. G-006-001. |
| REQ-006-003 | Two targets progress independently. The program compares models and observed dimensions on synthetic results. G-006-002. |

## Essential gate results

The two automatic gates are PASS. The Release compilation has zero warnings and zero errors. The 103 solution tests and the six probe scenarios pass. [GATES-006](GATES-006.md).

## Findings disposition

F-006-001 and F-006-002 are resolved locally. The request and response contracts are documented, with fixtures testing the correspondence between inputs and vectors. [FINDINGS-006](FINDINGS-006.md).

## Residual work

Qualification is on simulated services. Support for a specific compatible endpoint depends on its version and model. Public distribution qualification falls under LOT-009.

## Closure decision

Olivier accepted the convergence of the local candidate `0.4.0-preview.4`. The closure is ordinary and total according to SAW 3.2 §7.

## Historical convergences

First convergence of the lot.
