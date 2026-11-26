# Convergence — LOT-017

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-26T03:51:03  
Closed by: Olivier (owner of OD.AI)  
Decision: Acceptance of convergence in the chat on November 26, 2026.  
Convergence: TOTAL

## Result obtained

The [local candidate `0.4.0-preview.7`](CANDIDATE-017.md) provides document reranking via Cohere Rerank v2. The 123 fingerprints of the [SHA-256 manifest](../../artifacts/lot-017/manifest-sha256.txt) of the packages, the probe, and the logs have been verified.

## Differences from active requirements

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-017-001 | The client accepts a request, identified documents, and an optional limit. It reuses the explicit targets, profiles, and diagnostics. The probe verifies the request and the access mode to the Cohere provider. |
| REQ-017-002 | The adapter returns the identifiers, order, and ranking scores. Tests cover invalid inputs, protocol errors, and cancellation. The documentation describes the target limits. |

Both requirements are satisfied within the qualification scope by fixtures.

## Essential gate results

G-017-001 and G-017-002 are PASS on the same candidate. The 137 tests and the seven probe paths succeeded. Olivier validated the delivered path on November 26, 2026. [Gates](GATES-017.md)

## Findings disposition

F-017-001 and F-017-002 are resolved locally. The candidate documents the represented target and the tests attest to the conversion of indices into identifiers in the returned order. [Findings](FINDINGS-017.md)

## Residual work

The Cohere path was qualified with simulated responses. The qualification of the core from the installed packages falls under LOT-009. The Release compilation succeeded and NuGet reported the unavailability of its audit index. [Compilation Log](../../artifacts/lot-017/build.txt)

## Closure decision

Olivier accepted the total convergence and the closure of the local candidate `0.4.0-preview.7` by responding "validated" to the closure proposal. The closure is ordinary and total according to SAW 3.2 §7.

## Historical convergences

First convergence of the lot.
