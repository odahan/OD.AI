# Findings — LOT-017

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-017-001 — Initial qualification point

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T23:37:44  
Finding: The Cohere route is a primary qualification reference. Scores are documented in the provider context. [Cohere API](https://docs.cohere.com/v2/reference/rerank).  
Destinations: Local. The target and qualification level are recorded in the [candidate](CANDIDATE-017.md).

## F-017-002 — First adapter and qualification case

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T02:48:14  
Finding: Retain Cohere Rerank v2 as the first adapter, on `https://api.cohere.com/v2/rerank` with a key provided by the host. Use `rerank-v5.0-fast` as the reference model for the fixtures. The request transmits the texts and the optional limit `top_n`. The response provides input indices, scores, and an order to be returned with the original identifiers.  
Evidence: [Cohere Rerank v2 API Reference](https://docs.cohere.com/v2/reference/rerank) · [Cohere Rerank Models](https://docs.cohere.com/docs/rerank). Documentary verification.  
Impact: Prepare a synthetic case of three candidates where the provider returns indices 2 then 0 with a limit of two results. Verify the order, identifiers, and unchanged scores. Then cover the empty list, invalid limit, repeated candidate identifiers, repeated or out-of-bounds returned indices, and cancellation.  
Destinations: Local. The [contract tests](../../tests/OD.AI.Tests/RerankTests.cs) and the [probe](../../artifacts/lot-017/probe.txt) exercise these cases and attest to the preservation of the order, identifiers, and scores.
