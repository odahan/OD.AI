# Gates — LOT-020

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-020-001 — Contract Verification

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: REQ-020-001 and REQ-020-002 are verified on an identified candidate with dedicated programs.  
Method: Verify compliant and invalid outputs, image and document inputs, tool exchanges, and text chat regression on identified targets.  
Tested at: 2026-11-26T04:37:15  
Evaluated result: Local candidate OD.AI `0.4.0-preview.10`.  
Result: Structured outputs, PNG/JPEG and PDF inputs, host-controlled function exchanges, and text chat were verified on simulated responses. The 182 tests and the eight probe paths pass.  
Evidence: [Candidate and target](CANDIDATE-020.md) · [Tests](../../artifacts/lot-020/test.txt) · [Probe](../../artifacts/lot-020/probe.txt) · [Footprints](../../artifacts/lot-020/manifest-sha256.txt).

## G-020-002 — Validation of delivered path

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: The dedicated qualification program and documentation allow an OD.AI consumer to use the lot operations and understand the limits of the qualified targets.  
Validated at: 2026-11-26T04:38:25  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: [Local candidate OD.AI `0.4.0-preview.10`](CANDIDATE-020.md).  
Comment: Olivier confirmed the verdict by "validated" in the chat on November 26, 2026.
