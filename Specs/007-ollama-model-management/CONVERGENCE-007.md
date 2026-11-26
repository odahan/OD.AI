# Convergence — LOT-007

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-26T08:17:44  
Closed by: Olivier (owner of OD.AI)  
Decision: Acceptance of total convergence and closure in the chat on November 26, 2026.  
Convergence: TOTAL

## Result obtained

The local candidate `0.4.0-preview.12` provides explicit administration of Ollama models. The 124 footprints of the candidate and that of the real test log were re-verified. [Candidate](CANDIDATE-007.md) · [SHA-256 Manifest](../../artifacts/lot-007/manifest-sha256.txt)

## Differences from active requirements

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-007-001 | Installed and resident inventories are distinct and timestamped. Fixtures verify available metadata and absent and unknown states. The real test finds the tag installed after unloading. |
| REQ-007-002 | Fixtures verify authorizations, identity, progress, contention, and inspection after local cancellation. On Ollama `0.40.18`, the probe confirms the download with reuse of existing layers, the loading and unloading of `gemma4:12b`. |
| REQ-007-003 | The fixtures verify the preservation of residency during a profile change or client release and the refusal of mutations targeting a protected model. In real-time, a second OD.AI context observes the explicit unloading on the shared engine. |
| REQ-007-004 | The guide distinguishes between generation parameters, loading context, and retention. The real-time test confirms a context of 4,096 tokens and an expiration corresponding to two minutes. |

## Essential gate results

G-007-001, G-007-002 and G-007-003 are `PASS` on the same candidate. The 212 tests and the 14 simulated paths succeeded. Olivier validated the real-time test on November 26, 2026. [Gates](GATES-007.md) · [Real-time test log](../../artifacts/lot-007-live/gemma4-12b.txt)

## Findings disposition

F-007-001 and F-007-002 are resolved locally. The guide documents the distinction between engine acknowledgment and observed residency, as well as the host's role in protecting models on a shared engine. [Findings](FINDINGS-007.md) · [Guide](../../src/OD.AI/Package.md#ollama-model-administration)

## Residual work

The evidence on the real engine concerns Ollama `0.40.18` and `gemma4:12b`. The NuGet audit was disabled during the candidate restoration. The LM Studio qualification falls under LOT-008.

## Closure decision

Olivier accepted the total convergence of local candidate 0.4.0-preview.12 and the closing of the lot by responding "yes" to the closing proposal.

## Historical convergences

First lot convergence.
