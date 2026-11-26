# Convergence — LOT-002

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-25T00:48:42  
Closed by: Olivier (owner of OD.AI)  
Decision: Validation of the lot in the chat of November 25, 2026.  
Convergence: TOTAL

## Result obtained

The [OD.AI 0.2.0-preview.1 candidate](CANDIDATE-002.md), SHA-256 `1E8216E86F3D30829793E7D3A575BA313200399FD7AD6C0E4EB1711476BFFD36`, provides the chat via the official OpenAI API and via a compatible endpoint, as well as its [integration guide](../../src/OD.AI/Package.md).

## Differences from active requirements

The active requirements of [SPEC-002](SPEC-002.md) are satisfied.

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-002-001 | Official access with host-resolved key and compatible access with explicit choice of anonymous or key mode. Identity controls, isolated resolution, and session credential rejection proven by G-002-001. |
| REQ-002-002 | Official origin and compatible base fixed, HTTP policy and origin and path control applied before traffic. Redirection rejection proven with two servers by G-002-001. |
| REQ-002-003 | Distinct reachability and discovery, usable explicit model, and distinguished catalog results. Capabilities with provenance and option priority validated by G-002-002. |
| REQ-002-004 | Full chat and SSE stream by IChatClient, cancellation, timeout, errors, and stop without retry after fragments. G-002-003 verifies purged events and termination cases. |

## Essential gate results

G-002-001 to G-002-003 are `PASS` on the identified package, with 46 successful tests and the installed NuGet probe. G-002-004 records the human validation of the guide, access choices, and the capabilities table. Technical evidence pertains to the contracts exercised with stubs. See [GATES-002](GATES-002.md).

## Findings disposition

F-002-001 and F-002-002 are resolved locally. Lessons pertain to the isolation of authentication modes and the validation of SSE termination with cancellable reading. See [FINDINGS-002](FINDINGS-002.md).

## Residual work

Persistent profiles, WPF, and the TextAid toggle off-account fall under [LOT-003](../003-profiles-wpf/SPEC-003.md). Real-world uses of drivers will be qualified in their respective lots.

## Closure decision

Olivier validated in the chat the lot presented to him: "ok, lot 2 validated". Acceptance pertains to the identified candidate and the scope validated by the gates. The closure is ordinary and total according to SAW 3.2 §7.

## Historical convergences

First convergence of the lot.
