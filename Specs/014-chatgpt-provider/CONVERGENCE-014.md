# Convergence — LOT-014

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-25T22:11:32  
Closed by: Olivier (OD.AI owner)  
Decision: Acceptance of the convergence in the chat on November 25, 2026.  
Convergence: TOTAL

## Result obtained

The [local candidate 0.4.0-preview.2](CANDIDATE-014.md) qualifies the OD.AI account provider with an autonomous probe, on synthetic data. The packages and the published program are identified in the [manifest](../../artifacts/lot-014/manifest-sha256.txt).

## Differences from active requirements

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-014-001 | Explicit composition and prior refusal tested by G-014-001. Profiles and other routes remain usable. |
| REQ-014-002 | Explicit authentication, callback validation, consent, isolated settings, renewal, and logout qualified by G-014-002. The lock is provided by the host's shared vault. |
| REQ-014-003 | Catalog, authorized model, abandonment of an incomplete flow, terminal result, and purged diagnostics qualified by G-014-003. |
| REQ-014-004 | The published program dedicated to OD.AI executes the synthetic account cycle and passes the six probe scenarios. See G-014-004. |

## Essential gate results

The four automatic gates are PASS on the identified candidate. The Release compilation has zero warnings and zero errors. The 78 solution tests and the six published program scenarios pass. [GATES-014](GATES-014.md).

## Findings disposition

F-014-001 to F-014-003 are resolved locally. The validation reported for TextAid V136 is kept as a historical reference. The shared vault lock and the dedicated program constitute the specific evidence for OD.AI. [FINDINGS-014](FINDINGS-014.md).

## Residual work

Qualification covers the synthetic fixtures provided by the lot. Any potential real test falls under the distinct framework defined in SPEC-014. Public distribution qualification falls under LOT-009.

## Closure decision

Olivier accepted the convergence presented for the local candidate `0.4.0-preview.2`. The closure is ordinary and total according to SAW 3.2 §7.

## Historical convergences

First lot convergence.
