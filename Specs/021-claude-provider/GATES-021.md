# Gates — LOT-021

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-021-001 — Native contract and capabilities

Type: AUTO  
Status: PASS  
Defined at: 2026-11-26T00:06:45  
Condition: REQ-021-001 and REQ-021-002 are verified on an identified candidate.  
Method: Exercise the target and profile paths, the paginated catalog, the full and streaming chat, the advanced capabilities, and the failure cases with a dedicated OD.AI consumer and fixtures. Identify the provider, the API version, and the represented models.  
Tested at: 2026-11-26T04:55:09  
Evaluated result: Local candidate OD.AI `0.4.0-preview.11`.  
Result: The 197 tests and the 13 probe paths pass. The simulated responses cover the catalog and Messages at Anthropic version `2026-10-21`, including advanced capabilities on Sonnet 5.5 and Haiku 5.5.  
Evidence: [Candidate and targets](CANDIDATE-021.md) · [Tests](../../artifacts/lot-021/test.txt) · [Probe](../../artifacts/lot-021/probe.txt) · [Footprints](../../artifacts/lot-021/manifest-sha256.txt).

## G-021-002 — Validation of the delivered path

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-26T00:06:45  
Condition: An OD.AI consumer can configure Claude and identify the qualified capabilities and limits from the dedicated program and documentation.  
Validated at: 2026-11-26T05:01:46  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: [Local candidate OD.AI `0.4.0-preview.11`](CANDIDATE-021.md).  
Comment: Olivier confirmed the verdict by "validated" in the chat on November 26, 2026.
