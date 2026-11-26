# Gates — LOT-002

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

At each evaluation, identify the candidate by version, binary, revision, or manifest according to the result actually examined.

## G-002-001 — Identities and transport

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:46:22  
Condition: REQ-002-001, REQ-002-002. The checks of the method below correspond to the lot contract and provide the expected result on the identified candidate.  
Method: Two dummy origins receiving traces before and after redirection. Verify destination, paths, prior validation, absence of sending after refusal, and credential isolation, including in parallel.  
Tested at: 2026-11-25T00:41:58  
Evaluated result: OD.AI 0.2.0-preview.1 / SHA-256 1E8216E86F3D30829793E7D3A575BA313200399FD7AD6C0E4EB1711476BFFD36  
Result: Two distinct modes, keys resolved by reference at the time of operation, and absence of header in anonymous mode. Refused targets trigger no traffic. The server targeted by the redirection receives zero requests.  
Evidence: [OpenAiProviderTests](../../tests/OD.AI.Tests/OpenAiProviderTests.cs), [installed package probe](../../artifacts/lot-002/package-smoke.log). See [the candidate](CANDIDATE-002.md).

### Test history

- 2026-11-24T23:46:22 · TO TEST at definition. No results evaluated.

## G-002-002 — Catalog and settings

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:46:22  
Condition: REQ-002-003. The checks of the method below correspond to the lot contract and give the expected result on the identified candidate.  
Method: Empty, absent, and failed catalog fixtures, entered model, unknown options, zero, false, and omitted options. Verify results and request content.  
Tested at: 2026-11-25T00:41:58  
Evaluated result: OD.AI 0.2.0-preview.1 / SHA-256 1E8216E86F3D30829793E7D3A575BA313200399FD7AD6C0E4EB1711476BFFD36  
Result: Reachability is distinct from the catalog and the chat. Empty list, unsupported discovery, and error states are distinguished. An entered model works without a catalog. The mapping transmits explicit zero and false and omits absent values.  
Evidence: [OpenAiProviderTests](../../tests/OD.AI.Tests/OpenAiProviderTests.cs) and [TRX](../../artifacts/lot-002/lot-002.trx). See [the candidate](CANDIDATE-002.md).

### Test history

- 2026-11-24T23:46:22 · TO TEST at definition. No results evaluated.

## G-002-003 — Streaming and diagnostics

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:46:22  
Condition: REQ-002-004. The checks of the method below correspond to the lot contract and give the expected result on the identified candidate.  
Method: Test unit and flow with quota wrappers, refusal, absent model, delay, cancellation, and invalid termination. Verify traffic, absence of retry, and event purging.  
Tested at: 2026-11-25T00:41:58  
Evaluated result: OD.AI 0.2.0-preview.1 / SHA-256 1E8216E86F3D30829793E7D3A575BA313200399FD7AD6C0E4EB1711476BFFD36  
Result: The complete response and the SSE flow expected by hosts use IChatClient. Quota, rate limit, refusal, absent model, cancellation, delay, and incomplete flow are classified. Probes note no retries and traces are purged.  
Evidence: [OpenAiStreamingTests](../../tests/OD.AI.Tests/OpenAiStreamingTests.cs) and [TRX](../../artifacts/lot-002/lot-002.trx). See [the candidate](CANDIDATE-002.md).

### Test history

- 2026-11-24T23:46:22 · TO TEST at definition. No results evaluated.

## G-002-004 — Documented access

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-24T23:46:22  
Condition: REQ-002-001, REQ-002-003, REQ-002-004. Validate that the examples and the candidate's capabilities table allow a host to choose an access, configure the model, and understand the limits of the tested targets.  
Validated at: 2026-11-25T00:48:42  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: OD.AI 0.2.0-preview.1 SHA-256 1E8216E86F3D30829793E7D3A575BA313200399FD7AD6C0E4EB1711476BFFD36 and the included Package.md guide  
Comment: Olivier confirms in the chat "ok, lot 2 validated" after presentation of the result and the expected review in G-002-004. The recorded verdict is his acceptance of the presented candidate. The date is that of the recording.

### Test history

- 2026-11-24T23:46:22 · TO TEST at definition. No results evaluated.
