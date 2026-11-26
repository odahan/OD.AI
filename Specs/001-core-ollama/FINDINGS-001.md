# Findings — LOT-001

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-001-001 — Shared Ollama adapter already proven in source

Status: RESOLVED LOCALLY  
Found at: 2026-11-24T23:35:41  
Finding: TextAid uses OllamaSharp for its local and network targets, and MyLocalAgent uses the same audited version for chat, health, and the catalog. The lot includes a common adapter and contractual cases, with destination policies provided by the host.  
Evidence: TA-01, TA-06, MLA-01 and MLA-07 in the [inventory](../../../OD.AI-SAW-archive-2026-11-25/Docs/ExistingImplementations.md).  
Destinations: Local

## F-001-002 — Ownership of transports and MAF integration

Status: RESOLVED LOCALLY  
Found at: 2026-11-24T23:35:41  
Finding: TextAid and MyLocalAgent deploy their clients at different boundaries. The ownership of encapsulated transports, the early end of flow, and the interaction with MAF wrappers require proof on the retained dependencies.  
Evidence: TA-03, TA-05, MLA-02 and MLA-03.  
Impact: REQ-001-004, REQ-001-005 and G-001-004.  
Resolution: The client remains owned by the caller. The transport is released by OD.AI and the early end of flow cancels the reading. The MAF 1.22.0 test verifies that the client still belongs to the caller after execution and is released only once. Source: G-001-004.  
Destinations: Local

## F-001-003 — Measuring the first visible text

Status: RESOLVED LOCALLY  
Found at: 2026-11-24T23:35:41  
Finding: The identified TextAid code measures the first received event, which may contain only metadata. The OD.AI instrumentation must demonstrate that it differentiates between the first event and the first text.  
Evidence: TA-05 and EC-06.  
Impact: REQ-001-006 and G-001-005.  
Resolution: The first event without text does not trigger FirstVisibleText. The probe blocks the flow after this metadata, then verifies that the first text produces only one correlated event. Source: G-001-005.  
Destinations: Local

## F-001-004 — Cancellation of the Ollama stream reading

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T00:07:46  
Finding: The reading path of the studied OllamaSharp client does not pass the token to the line reading. Consequently, the lot retains the OllamaSharp protocol types and manages the transport as well as the cancelable reading in the OD.AI adapter.  
Evidence: [OllamaSharp source at the package revision](https://raw.githubusercontent.com/awaescher/OllamaSharp/b1b408df43a2a13a29e8db9de3130fa6f44aacc9/src/OllamaSharp/OllamaApiClient.cs), [adapter](../../src/OD.AI/OllamaTransport.cs), G-001-004.  
Destinations: Local
