# Findings — LOT-007

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-007-001 — Different residence semantics

Status: RESOLVED LOCALLY  
Found at: 2026-11-24T23:46:22  
Finding: TA-01, MLA-05, VD-01 and VC-01 do not use the same preheating, identity proof, and unloading conventions. The common translation must expose these limits.  
Evidence: TA-01, MLA-05, VD-01, LT-01, VC-01 and EC-07. See the context of [SPEC-007](SPEC-007.md).  
Destinations: Local. The Ollama acknowledgment and the residence observation are exposed separately. The release of a client retains its transport release semantics. [Guide](../../src/OD.AI/Package.md#ollama-model-administration)

## F-007-002 — Ollama 0.40.18 contract and shared engine

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T07:57:15  
Finding: The `0.40.18` contract separates `/api/tags`, `/api/ps` and `/api/show`. The download can be shared with other clients. Loading and unloading occur via a generation with an empty prompt. A null `keep_alive` triggers the expiration request. The result of this request and the observed state remain distinct pieces of information.  
Evidence: [Native contract](https://github.com/ollama/ollama/blob/v0.40.18/docs/api.md) · [Versioned server code](https://github.com/ollama/ollama/blob/v0.40.18/server/routes.go) · [Residence and concurrency FAQ](https://docs.ollama.com/faq#how-do-i-keep-a-model-loaded-in-memory-or-make-it-unload-immediately).  
Impact: Model selection is explicit. A difference between installed and resident digests is refused before mutation. Host authorization protects consumers whose usage it knows, while other consumers escape connector control. A cancellation cuts the local wait and is then evaluated by independent inspection.  
Destinations: Local. Semantics and proofs on fixtures are documented in the [candidate](CANDIDATE-007.md).
