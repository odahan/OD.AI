# Gates — LOT-017

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-017-001 — Contract Verification

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: REQ-017-001 and REQ-017-002 are verified on an identified candidate with dedicated programs.  
Method: Verify the correspondence between candidates and results, order, limit, and errors on fixtures, then verify end-to-end a dedicated provider path.  
Tested at: 2026-11-26T02:55:57  
Evaluated result: Local candidate OD.AI `0.4.0-preview.7`.  
Result: Contract verifications and the complete Cohere adapter path pass on simulated responses. The 137 tests and the seven probe paths succeeded.  
Evidence: [Evaluated candidate and target](CANDIDATE-017.md) · [Tests](../../artifacts/lot-017/test.txt) · [Probe](../../artifacts/lot-017/probe.txt) · [Footprints](../../artifacts/lot-017/manifest-sha256.txt).

## G-017-002 — Delivered Path Validation

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: The dedicated qualification program and documentation allow an OD.AI consumer to use the lot operations and understand the limits of the qualified targets.  
Validated at: 2026-11-26T03:35:17  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: [Local candidate OD.AI `0.4.0-preview.7`](CANDIDATE-017.md).  
Comment: Olivier confirmed the verdict as "validated" in the chat on November 26, 2026.
