# Gates — LOT-018

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-018-001 — Contract verification

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: REQ-018-001 and REQ-018-002 are verified on an identified candidate with dedicated programs.  
Method: Verify formats, options, results, and cancellation on fixtures, then verify end-to-end transcription and synthesis in a dedicated consumer.  
Tested at: 2026-11-26T04:03:06  
Evaluated result: Local candidate OD.AI `0.4.0-preview.8`.  
Result: Both ElevenLabs paths pass on simulated responses. The 148 tests and the nine paths of the dedicated probe succeeded.  
Evidence: [Candidate and targets](CANDIDATE-018.md) · [Tests](../../artifacts/lot-018/test.txt) · [Probe](../../artifacts/lot-018/probe.txt) · [Footprints](../../artifacts/lot-018/manifest-sha256.txt).

## G-018-002 — Validation of the delivered path

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-25T23:37:44  
Condition: The dedicated qualification program and documentation allow an OD.AI consumer to use the lot operations and understand the limits of the qualified targets.  
Validated at: 2026-11-26T04:11:50  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: [Local candidate OD.AI `0.4.0-preview.8`](CANDIDATE-018.md).  
Comment: Olivier confirmed the verdict by "validated" in the chat on November 26, 2026.
