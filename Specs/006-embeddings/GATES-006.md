# Gates — LOT-006

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-006-001 — Contract and cardinality

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-006-001, REQ-006-002.  
Method: Exercise dummy Ollama and OpenAI transports, lots, and invalid responses.  
Tested at: 2026-11-25T23:22:18  
Evaluated result: [OD.AI 0.4.0-preview.4](CANDIDATE-006.md).  
Result: PASS.  
Evidence: Controlled Ollama, OpenAI, and compatible requests. Validation of empty and invalid lots, indices, order, dimensions, cardinality, and unfinished numbers. Capabilities evaluated separately from chat. Verified cancellation, expiration, and purged diagnostics. [Test log](../../artifacts/lot-006/test.txt).

## G-006-002 — Targets and dimensions

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-006-003.  
Method: Execute an OD.AI program with two targets and compare the observed signatures and dimensions.  
Tested at: 2026-11-25T23:22:18  
Evaluated result: [Published probe and candidate manifest](CANDIDATE-006.md).  
Result: PASS.  
Evidence: The probe executes parallel generation on Ollama and OpenAI targets with two models and dimensions. It verifies the model identifier, observed dimensions, and coordinates in input order. The six scenarios pass. [Probe log](../../artifacts/lot-006/probe.txt).
