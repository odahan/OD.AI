# Gates — LOT-019

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-019-001 — Contract Verification

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: REQ-019-001 and REQ-019-002 are verified on an identified candidate with dedicated programs.  
Method: Verify the image result, format, options, and errors with fixtures, then perform an end-to-end check of a dedicated provider path.  
Tested at: 2026-11-26T04:22:43  
Evaluated result: Local candidate OD.AI `0.4.0-preview.9`.  
Result: The OpenAI Images path passes on simulated responses. The 163 tests and the 10 paths of the dedicated program succeeded.  
Evidence: [Candidate and target](CANDIDATE-019.md) · [Tests](../../artifacts/lot-019/test.txt) · [Probe](../../artifacts/lot-019/probe.txt) · [Footprints](../../artifacts/lot-019/manifest-sha256.txt).

## G-019-002 — Delivered Path Validation

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: The dedicated qualification program and documentation allow an OD.AI consumer to use the lot operations and understand the limits of the qualified targets.  
Validated at: 2026-11-26T04:24:40  
Validated by: Olivier (OD.AI owner)  
Evaluated result: [Local candidate OD.AI `0.4.0-preview.9`](CANDIDATE-019.md).  
Comment: Olivier confirmed the verdict as "validated" in the chat on November 26, 2026.
