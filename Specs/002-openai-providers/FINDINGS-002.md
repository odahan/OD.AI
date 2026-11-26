# Findings — LOT-002

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-002-001 — Mandatory key according to host

Status: RESOLVED LOCALLY  
Found at: 2026-11-24T23:46:22  
Finding: TA-02 allows anonymous mode, while MLA-01 requires a key. Credential resolution and destination policy must reconcile these paths without mixing modes.  
Evidence: TA-02, MLA-01, EC-03, EC-04 and EC-06. UC-01, UC-02 and UC-06. See the context of [SPEC-002](SPEC-002.md).  
Resolution: Official mode requires a key reference. Compatible mode chooses separately between anonymous and key. The host resolver returns a credential category and OD.AI refuses account sessions. The package probe verifies the absence of transfer after redirection. Sources: G-002-001 and [candidate](CANDIDATE-002.md).  
Destinations: Local

## F-002-002 — Validating SSE termination at the protocol level

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T00:41:58  
Finding: The result must distinguish received fragments from successful termination. The OpenAI SDK protocol level provides access to the raw flow. OD.AI recognizes the termination pattern then the sentinel and maintains cancellation during reading.  
Evidence: [Transport and SSE reading](../../src/OD.AI/OpenAiTransport.cs), [event analysis](../../src/OD.AI/OpenAiChatResponse.cs), G-002-003.  
Destinations: Local
