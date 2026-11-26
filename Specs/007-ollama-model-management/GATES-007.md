# Gates — LOT-007

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

At each evaluation, identify the candidate by version, binary, revision, or manifest according to the result actually examined.

## G-007-001 — Inspection and authorized operations

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:46:22  
Condition: REQ-007-001, REQ-007-002. The checks of the method below correspond to the lot contract and give the expected result on the identified candidate.  
Method: Simulate inventories and progression, approvals and refusals, cancellation followed by inspection, protocol error, and identity constraints.  
Tested at: 2026-11-26T08:06:53  
Evaluated result: Local candidate `0.4.0-preview.12`, simulated Ollama contract `0.40.18`.  
Result: Inventories, host decisions, progression, protocol errors, identity control, and independent inspections after cancellation were verified on fixtures.  
Evidence: [Probe](../../artifacts/lot-007/probe.txt) · [Tests](../../artifacts/lot-007/test.txt) · [Candidate](CANDIDATE-007.md).

## G-007-002 — Isolated chat residency

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:46:22  
Condition: REQ-007-002, REQ-007-003, REQ-007-004. The checks of the method below correspond to the lot contract and give the expected result on the identified candidate.  
Method: Two clients and a protected model, traffic analysis during a profile change or a release, then authorized operations on a simulated engine and context/retention mapping.  
Tested at: 2026-11-26T08:06:53  
Evaluated result: Local candidate `0.4.0-preview.12`, simulated Ollama contract `0.40.18`.  
Result: The two chat clients and the profile change maintain simulated residency. The protected model is refused before request. Explicit loading and unloading transmit the expected context and retention.  
Evidence: [Probe](../../artifacts/lot-007/probe.txt) · [Tests](../../artifacts/lot-007/test.txt) · [Manifest](../../artifacts/lot-007/manifest-sha256.txt).

## G-007-003 — Ollama operations on an authorized engine

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-24T23:46:22  
Condition: REQ-007-001, REQ-007-002, REQ-007-003, REQ-007-004. On identified version and model, validate inventory different from residency, progression, real result, and effect of explicit unloading on other test consumers.  
Validated at: 2026-11-26T08:15:13  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: Real probe successful on November 26, 2026, on candidate `0.4.0-preview.12`, Ollama `0.40.18` and `gemma4:12b`. The second context confirmed that the tag was still installed after unloading and that the model was no longer resident. [Test log](../../artifacts/lot-007-live/gemma4-12b.txt).  
Comment: Olivier validated the real test by "validated" in the chat on November 26, 2026. See the [real path](CANDIDATE-007.md#g-007-003-on-authorized-engine).
