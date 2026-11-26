# Findings — LOT-006

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-006-001 — Qualification base

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T21:47:33  
Finding: Vendor reference documents will allow identification of the actual coverage of options and dimensions.  
Evidence: D-005.  
Destinations: CANDIDATE-006 and G-006-001. Documented contracts served as request and response fixtures. [Ollama](https://docs.ollama.com/api/embed) · [OpenAI](https://developers.openai.com/api/reference/resources/embeddings/methods/create).

## F-006-002 — Vector position and observed dimensions

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T23:22:18  
Finding: Ollama returns a positional array. OpenAI and qualified compatible paths identify each vector by an index. Both forms require cardinality and dimension verification before returning the lot to the consumer.  
Evidence: Tests return unordered OpenAI results, repeated, missing, or out-of-bounds indices, empty vectors, and inconsistent dimensions. The probe also verifies the models and dimensions of two independent targets.  
Destinations: G-006-001, G-006-002 and candidate `0.4.0-preview.4`.
