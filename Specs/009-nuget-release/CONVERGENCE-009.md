# Convergence — LOT-009

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-26T07:49:10  
Closed by: Olivier (owner of OD.AI)  
Decision: Acceptance of convergence on the test feed in the chat on November 26, 2026.  
Convergence: TOTAL

## Result obtained

The [local candidate `0.4.0-preview.11`](CANDIDATE-009.md) gathers the `OD.AI` and `OD.AI.Wpf` archives on an isolated stream, with `0.4.0-preview.10` as the return point. The 108 fingerprints of the evidence and packages were re-verified. [SHA-256 Manifest](../../artifacts/lot-009/manifest-sha256.txt)

## Differences from active requirements

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-009-001 | The candidate documents the delivered core, the .NET targets, the dependency bounds, the profile compatibility, and the limits per provider. LOT-007 and LOT-008 fall under the administration path. |
| REQ-009-002 | The CLI and the WPF consumer load the packages from the local stream. The restored graph, the versions, and the DLL fingerprints were checked. The locked restoration succeeded. |
| REQ-009-003 | The consumers successively load `0.4.0-preview.10`, `0.4.0-preview.11`, then `0.4.0-preview.10`. The synthetic Ollama and OpenAI profiles and their parameters are preserved at each step. |
| REQ-009-004 | The release notes, provenance, restoration instructions, and the distribution procedure are attached to the local candidate. Olivier accepted its scope and its version. The verification of archives retrieved from the public stream follows any authorized publication. |
| REQ-009-005 | The 197 tests and the 81 paths of the ten probes pass through the installed packages. The matrix links the core capabilities, including native Claude, to their examples, limits, and evidence. |

The five requirements are satisfied for the candidate on the test stream.

## Essential gate results

The four gates are PASS on the `0.4.0-preview.11` candidate. G-009-002 also uses `0.4.0-preview.10` as the return point. [Gates](GATES-009.md)

## Findings disposition

F-009-001 and F-009-002 are resolved locally. The candidate documents the evaluated archives and the retrieval limit for files with Claude profiles. [Findings](FINDINGS-009.md)

## Residual work

The provider calls were simulated and the NuGet audit was disabled for offline restoration. Any public publication falls under a separate decision and will trigger the verification of packages retrieved from the public stream. [Distribution procedure](CANDIDATE-009.md#distribution)

## Closure decision

Olivier accepted the total convergence and the closure of the local candidate `0.4.0-preview.11` on the test stream by responding "validated" to the closure proposal. Any public distribution falls under a separate decision.

## Historical convergences

First convergence of the lot.
