# Gates — LOT-008

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

At each evaluation, identify the candidate by version, binary, revision, or manifest according to the result actually examined.

## G-008-001 — Compatible and native contracts

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:46:22  
Condition: REQ-008-001, REQ-008-002, REQ-008-003, REQ-008-004. The verifications of the method below correspond to the lot contract and give the expected result on the identified candidate.  
Method: Versioned fixtures covering catalog, flows, administration refusal, loading identifiers, progression, cancellation, and non-exposed options. Verify access independence and absence of fallback.  
Tested at: 2026-11-26T22:13:46  
Evaluated result: Local candidate 0.4.0-preview.13 and native fixtures v1.  
Result: The 224 .NET tests and the nine extended chat paths succeed.  
Evidence: [Candidate](CANDIDATE-008.md), [tests](../../artifacts/lot-008/test.txt), [fixtures](../../tests/OD.AI.Tests/LmStudioAdministrationTests.cs).

## G-008-002 — Qualification on reference engine

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-24T23:46:22  
Condition: REQ-008-001, REQ-008-002, REQ-008-003, REQ-008-004. Validate the capability matrix, model selection, explicit target, and authorized operations on identified instances, with an observation of effects on memory and other consumers.  
Validated at: 2026-11-26T22:15:32  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: Candidate 0.4.0-preview.13 on LM Studio 0.4.29+2. Download, loading, unloading, and control of the witness model succeeded.  
Comment: Olivier validated the test after following live in LM Studio the requests, the loaded models, and the error of the first attempt. See the [qualification folder](CANDIDATE-008.md#test-on-classic-lm-studio).
