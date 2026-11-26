# Convergence — LOT-005

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-25T23:05:39  
Closed by: Olivier (owner of OD.AI)  
Decision: Acceptance of the convergence in the chat of November 25, 2026.  
Convergence: TOTAL

## Result obtained

The [local OD.AI and OD.AI.Wpf `0.4.0-preview.3` packages and the Windows probe](CANDIDATE-005.md) qualify advanced profiles with MAF `1.22.0` and the WPF editor. The same assembly of each library is present in the probe and in the NuGet identified by the [manifest](../../artifacts/lot-005/manifest-sha256.txt).

## Differences from active requirements

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-005-001 | Two connections and two profile revisions are performed. The already acquired client keeps its target. Missing profiles and inconsistent store responses fail before transport. G-005-001. |
| REQ-005-002 | Complete call and flow via `ChatClientAgent` and distinction of the three capacity states. G-005-002. |
| REQ-005-003 | Two executions progress independently. Cancellation and early stop do not restart any request. The owner releases each transport once. G-005-002. |
| REQ-005-004 | Chosen profile, refusal and error state, purged diagnostic and cancellation are verified on WPF dispatcher. G-005-003. |

## Essential gate results

The three automatic gates are PASS. The Release compilation succeeds without warning or error. The 85 solution tests and the eight Windows probe scenarios pass. [GATES-005](GATES-005.md).

## Findings disposition

F-005-001 and F-005-002 are resolved locally. The MAF consumer is identified and the refusal of inconsistent store responses is verified. [FINDINGS-005](FINDINGS-005.md).

## Residual work

Qualification is based on simulated services and targets the identified MAF version. Public distribution qualification falls under LOT-009.

## Closure decision

Olivier accepted the convergence of the local candidate `0.4.0-preview.3`. The closure is ordinary and total according to SAW 3.2 §7.

## Historical convergences

First convergence of the lot.
