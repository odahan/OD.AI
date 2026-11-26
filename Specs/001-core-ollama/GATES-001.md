# Gates — LOT-001

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

The candidate identifier will be filled in during evaluations. Use a package version accompanied by a build identifier, a manifest, or another durable identification of this result.

## G-001-001 — Minimal consumer and installation

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:35:41  
Condition: REQ-001-001. A .NET 10 project uses the package from the candidate. It acquires an anonymous Ollama client in one instruction and calls a doubled server. No provider I/O before inference, no persistence, and no WPF or MAF dependency from the core.  
Method: Install from a local stream, compile, and run the instrumented consumer. Inspect the transitive graph and traces on the store side, application file system, and transport.  
Tested at: 2026-11-25T00:07:46  
Evaluated result: OD.AI 0.1.0-preview.1 / SHA-256 B9CF5194D62153669E3C9998F652858DC757C6318E0A707064AEC610FBFBA653  
Result: Consumer installed from the package, dummy response, and graph without WPF or MAF. No writing in the working directory.  
Evidence: [Package probe](../../artifacts/lot-001/package-smoke.log), [consumer compilation](../../artifacts/lot-001/sample-build.log), [ConnectionTests](../../tests/OD.AI.Tests/ConnectionTests.cs). See the [candidate and the TRX](CANDIDATE-001.md).

### Test history

- 2026-11-24T23:35:41 · TO TEST at definition. No result evaluated.

## G-001-002 — Ollama, catalog and destination

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:35:41  
Condition: REQ-001-002. Only the chosen model and endpoint are used. Reachability, empty list, failed catalog, and missing model are identifiable. Forbidden targets cause no traffic.  
Method: Capture requests from two dummy endpoints. Verify default loopback, accepted network, private HTTP with and without permission, forbidden URI, catalog, and absence of fallback.  
Tested at: 2026-11-25T00:07:46  
Evaluated result: OD.AI 0.1.0-preview.1 / SHA-256 B9CF5194D62153669E3C9998F652858DC757C6318E0A707064AEC610FBFBA653  
Result: Default loopback, explicit endpoints, private HTTP permission, forbidden target refusal, empty and error catalog, missing model and refused redirection.  
Evidence: [ConnectionTests](../../tests/OD.AI.Tests/ConnectionTests.cs), [package probe](../../artifacts/lot-001/package-smoke.log). See the [candidate and the TRX](CANDIDATE-001.md).

### Test history

- 2026-11-24T23:35:41 · TO TEST at definition. No results evaluated.

## G-001-003 — Memory profiles, options and concurrency

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:35:41  
Condition: REQ-001-003 and REQ-001-004. An acquisition resolves the expected version of the profile. Independent requests and cancellations. No instrumented OD.AI work executes on the UI thread.  
Method: Use an STA thread with a controlled UI context and dummies with blocking signals. Verify dispatcher progress, threads, target revision during flow, and zero/false or omitted explicit options.  
Tested at: 2026-11-25T00:07:46  
Evaluated result: OD.AI 0.1.0-preview.1 / SHA-256 B9CF5194D62153669E3C9998F652858DC757C6318E0A707064AEC610FBFBA653  
Result: Profile snapshots and zero/false/omitted options verified. The STA thread continues its work during a blocked flow, and the second call succeeds independently of the first cancellation.  
Evidence: [ConnectionTests](../../tests/OD.AI.Tests/ConnectionTests.cs) and [InferenceTests](../../tests/OD.AI.Tests/InferenceTests.cs). See the [candidate and the TRX](CANDIDATE-001.md).

### Test history

- 2026-11-24T23:35:41 · TO TEST at definition. No results evaluated.

## G-001-004 — Flow, release and MAF

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:35:41  
Condition: REQ-001-004 and REQ-001-005. Full chat and streaming, distinct errors, unique cleanup, premature stop without retry and MAF integration by standard type.  
Method: Execute a MAF consumer with a spy transport. Verify normal end, interruption, cancellation, timeout, client and transport release trace and absence of residence operation. Identify the actually tested MAF version.  
Tested at: 2026-11-25T00:07:46  
Evaluated result: OD.AI 0.1.0-preview.1 / SHA-256 B9CF5194D62153669E3C9998F652858DC757C6318E0A707064AEC610FBFBA653  
Result: Full response, first fragment, normal end and missing end. Cancellation and timeout interrupt a blocked read. MAF 1.22.0 uses the standard client. The owner releases the transport once and no residence operation is issued.  
Evidence: [InferenceTests](../../tests/OD.AI.Tests/InferenceTests.cs), [FailureEventTests](../../tests/OD.AI.Tests/FailureEventTests.cs). See the [candidate and the TRX](CANDIDATE-001.md).

### Test history

- 2026-11-24T23:35:41 · TO TEST at definition. No results evaluated.

## G-001-005 — Structured events and hook isolation

Type: AUTO  
Status: PASS  
Defined at: 2026-11-24T23:35:41  
Condition: REQ-001-006. Coverage of lot events, correlation, first visible text, redaction, and inference result independent of the hook.  
Method: Inject metadata before text, events of each type, absent, slow, faulty, blocked and saturated hook. Verify nominal delivery, observable losses, off-UI thread execution and cleanup termination.  
Tested at: 2026-11-25T00:07:46  
Evaluated result: OD.AI 0.1.0-preview.1 / SHA-256 B9CF5194D62153669E3C9998F652858DC757C6318E0A707064AEC610FBFBA653  
Result: Correlated and purged events, first text distinguished from metadata, off-STA notifications, observable losses and inference independent of a failing or blocked hook.  
Evidence: [EventTests](../../tests/OD.AI.Tests/EventTests.cs), [FailureEventTests](../../tests/OD.AI.Tests/FailureEventTests.cs) and STA cases in [InferenceTests](../../tests/OD.AI.Tests/InferenceTests.cs). See the [candidate and the TRX](CANDIDATE-001.md).

### Test history

- 2026-11-24T23:35:41 · TO TEST at definition. No results evaluated.

## G-001-006 — Ergonomics validation on the candidate

Type: HUMAN  
Status: PASS  
Defined at: 2026-11-24T23:35:41  
Condition: The owner verifies on an identified candidate the creation in one instruction, the recall from memory and the wiring of an event collector from the delivered examples. Direct acquisition remains understandable for an integrator without prior context.  
Validated at: 2026-11-25T00:25:29  
Validated by: Olivier (owner of OD.AI)  
Evaluated result: OD.AI 0.1.0-preview.1 SHA-256 B9CF5194D62153669E3C9998F652858DC757C6318E0A707064AEC610FBFBA653, with GraniteTranslate.exe SHA-256 769BE94D68F25FE0C308BDC369FD298D90A33B6C4E75EC0D75A7D7B8EA92C078  
Comment: Olivier confirms that his GraniteTranslate test works and authorizes the closing of the lot. His reported test concerns the direct consumer and the granite4:3b model. The memory recall and the hook are presented in the delivered examples and verified by G-001-003 and G-001-005. The recorded human verdict is his acceptance of the candidate. The date is that of the recording.

### Test history

- 2026-11-24T23:35:41 · TO TEST at definition. No results evaluated.
