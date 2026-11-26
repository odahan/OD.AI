# Convergence — LOT-015

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-25T23:53:02  
Closed by: Olivier (owner of OD.AI)  
Decision: Acceptance of the convergence in the chat on November 25, 2026.  
Convergence: TOTAL

## Result obtained

The [local candidate `0.4.0-preview.5`](CANDIDATE-015.md) provides in-memory statistics per chat client instance. The [SHA-256 manifest](../../artifacts/lot-015/manifest-sha256.txt) identifies the packets and the probe.

## Differences from active requirements

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-015-001 | A service accessible via `GetService<ChatSessionStatistics>()` provides a coherent snapshot. Tests cover isolation between clients, concurrent calls, and collection without event subscription. |
| REQ-015-002 | The report distinguishes terminal states, accumulates durations, and reports the time to first text in streaming. Coverage is distinct for each token metric. Tests cover repeated blocks and partial or missing data. |

Both requirements are satisfied on the presented candidate.

## Essential gate results

G-015-001 and G-015-002 are PASS. The Release compilation passes without warnings, the 108 tests and the six probe paths succeed. Olivier validated the delivered path. [Gates](GATES-015.md).

## Findings disposition

F-015-001 is resolved locally. Statistics are collected directly on the client and counter availability is documented by transport. [Findings](FINDINGS-015.md).

## Residual work

The qualification of LOT-015 uses simulated responses. The qualification of the core from the installed packets falls under LOT-009.

## Closure decision

Olivier accepted the total convergence of the local candidate `0.4.0-preview.5`. The closure is ordinary and total according to SAW 3.2 §7.

## Historical convergences

First convergence of the lot.
