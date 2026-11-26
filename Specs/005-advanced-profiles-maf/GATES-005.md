# Gates — LOT-005

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-005-001 — Resolution and profiles

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-005-001.  
Method: Synthetic fixtures of connections, aliases, invalid profiles, and configuration snapshots.  
Tested at: 2026-11-25T22:55:02  
Evaluated result: [OD.AI 0.4.0-preview.3 and Windows probe](CANDIDATE-005.md).  
Result: PASS.  
Evidence: Memory isolation and persistence, connection and revision selection, rejection of missing or inconsistent profiles. Captured requests identify the acquired target before and after editing. [Test log](../../artifacts/lot-005/test.txt).

## G-005-002 — Interoperability and lifetime

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-005-002, REQ-005-003.  
Method: Execute the MAF consumer with duplicates, cancellation, concurrency, and flow stop.  
Tested at: 2026-11-25T22:55:02  
Evaluated result: [OD.AI 0.4.0-preview.3 and MAF 1.22.0 probe](CANDIDATE-005.md).  
Result: PASS.  
Evidence: Complete call and concurrent MAF flows, three capability states, cancellation and early termination without retry, exact cleanup by the owner, and distinct terminal events. [Probe log](../../artifacts/lot-005/probe.txt).

## G-005-003 — WPF consumer

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-005-004.  
Method: Test profile selection, error state, and diagnostics with a dedicated program.  
Tested at: 2026-11-25T22:55:02  
Evaluated result: [OD.AI.Wpf 0.4.0-preview.3 and Windows probe](CANDIDATE-005.md).  
Result: PASS.  
Evidence: Selection of two profiles, missing profile error, simulated discovery rejection with purged diagnostic, cancellation, and preservation of manual input. [Probe log](../../artifacts/lot-005/probe.txt).
