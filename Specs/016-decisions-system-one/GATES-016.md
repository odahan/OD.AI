# Gates — LOT-016

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-016-001 — Contract Verification

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: REQ-016-001 and REQ-016-002 are verified on an identified candidate with dedicated programs.  
Method: Verify the three result types on dedicated fixtures and verify the two System One adapters. Identify the model, provider, and access mode in the proofs.  
Tested at: 2026-11-26T02:29:54  
Evaluated result: Local candidate OD.AI `0.4.0-preview.6`.  
Result: The three result contracts are verified on the two adapters by fixtures. The 120 tests and the eight paths of the dedicated consumer pass.  
Evidence: [Candidate and evaluated targets](CANDIDATE-016.md) · [Tests](../../artifacts/lot-016/test.txt) · [Probe](../../artifacts/lot-016/probe.txt) · [Footprints](../../artifacts/lot-016/manifest-sha256.txt).

## G-016-002 — Delivered path validation

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: The dedicated qualification program and documentation allow an OD.AI consumer to use the lot operations and understand the limits of the qualified targets.  
Validated at: 2026-11-26T02:45:58  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: [Local candidate OD.AI `0.4.0-preview.6`](CANDIDATE-016.md).  
Comment: Olivier confirmed the verdict in the chat on November 26, 2026, by replying “Approved.”
