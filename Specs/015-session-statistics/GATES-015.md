# Gates — LOT-015

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-015-001 — Contract Verification

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: REQ-015-001 and REQ-015-002 are verified on an identified candidate with dedicated programs.  
Method: Test isolation, concurrency, the three terminal states, time to first text, incomplete counters, and absence of double counting on simulated transports.  
Tested at: 2026-11-25T23:49:13  
Evaluated result: [Local candidate `0.4.0-preview.5`](CANDIDATE-015.md).  
Result: Release compilation without warnings, 108 tests and six dedicated paths succeeded. The core binary in the probe matches the NuGet.  
Evidence: [Tests](../../artifacts/lot-015/test.txt) · [Probe](../../artifacts/lot-015/probe.txt) · [Manifest](../../artifacts/lot-015/manifest-sha256.txt).

## G-015-002 — Delivered Path Validation

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: The dedicated qualification program and documentation allow an OD.AI consumer to use the lot's operations and understand the limits of the qualified targets.  
Validated at: 2026-11-25T23:51:47  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: [Local candidate `0.4.0-preview.5`](CANDIDATE-015.md).  
Comment: Validation of gates communicated in the chat on November 25, 2026.
