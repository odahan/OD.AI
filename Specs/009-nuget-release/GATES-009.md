# Gates — LOT-009

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-009-001 — Installation and dependencies

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-009-001, REQ-009-002.  
Method: Install the test feed into clean consumers and verify identity, graph, and execution.  
Tested at: 2026-11-26T07:42:00  
Evaluated result: Local candidate OD.AI and OD.AI.Wpf `0.4.0-preview.11`.  
Result: The minimal CLI and the WPF consumer load the DLLs issued from the isolated feed. Acquisitions and graphs were checked, and the qualification solution restores in locked mode.  
Evidence: [Minimal CLI](../../artifacts/lot-009/reports/core-run.txt) · [Graphs](../../artifacts/lot-009/reports/installed-graphs.txt) · [Identities](../../artifacts/lot-009/reports/installed-identities.txt) · [Candidate](CANDIDATE-009.md).

## G-009-002 — Upgrade and recovery

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-009-003.  
Method: Verify installed versions and fixture preservation between installation, upgrade, and restoration.  
Tested at: 2026-11-26T07:42:00  
Evaluated result: Candidate `0.4.0-preview.11` with `0.4.0-preview.10` as the rollback point.  
Result: The expected packages were loaded at each step. Both Ollama and OpenAI profiles were reread and their acquired clients at each phase. The profile file retains the same footprint.  
Evidence: [Installation](../../artifacts/lot-009/reports/initialize-run.txt) · [Upgrade](../../artifacts/lot-009/reports/upgrade-run.txt) · [Rollback](../../artifacts/lot-009/reports/rollback-run.txt) · [Footprints](../../artifacts/lot-009/reports/profile-hashes.txt).

## G-009-003 — Candidate acceptance

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-009-004.  
Method: Record the nominal acceptance of the scope and version. All external distribution follows its own distinct decision.  
Validated at: 2026-11-26T07:47:47  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: [Local candidate OD.AI and OD.AI.Wpf `0.4.0-preview.11`](CANDIDATE-009.md).  
Comment: Olivier accepted the scope and version of the local candidate by "validated" on November 26, 2026. Public distribution is subject to a separate authorization.

## G-009-004 — Coverage of the installed core

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: REQ-009-005.  
Method: Execute the dedicated core paths from the installed packages with synthetic fixtures. Verify the presence of examples and corresponding entries in the capability matrix, then attach the vendor qualification proofs to the candidate.  
Tested at: 2026-11-26T07:42:00  
Evaluated result: Local candidate OD.AI and OD.AI.Wpf `0.4.0-preview.11`.  
Result: The 197 tests and the 81 paths of the ten probes pass from the installed packages. The 12 example sections are present in the package guide and the matrix links each capability to its proofs, including native Claude.  
Evidence: [Tests](../../artifacts/lot-009/reports/installed-tests.txt) · [Coverage Check](../../artifacts/lot-009/reports/coverage.txt) · [Claude Probe](../../artifacts/lot-009/reports/OD.AI.ClaudeProbe.txt) · [Matrix](CANDIDATE-009.md#qualified-capabilities-matrix).
