# Findings — LOT-016

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-016-001 — Initial qualification point

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T23:37:44  
Finding: TypeSafe and Ollama document System One. The capability must be qualified for the combination of provider, endpoint, access, and model. See [TypeSafe](https://api.typesafe.ai/docs) and [Ollama](https://docs.ollama.com/api/systemone).  
Destinations: Local. The targets and the qualification mode are taken from the [candidate](CANDIDATE-016.md).

## F-016-002 — Documented contract and initial targets

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T23:57:27  
Finding: Both providers document `POST /v1/systemone` for questions `choice`, `noul`, and `score`. The binary result `noul` is a probability of true. The score is the weighted average of levels whose index starts at zero. Ollama documents 2 to 26 options and 2 to 10 levels.  
Evidence: [OpenAPI TypeSafe](https://api.typesafe.ai/openapi.json) and [Ollama guide](https://docs.ollama.com/capabilities/decision). Documentary verification.  
Impact: Initial targets of the fixtures: TypeSafe on `https://api.typesafe.ai` with API key and the documented alias `jev-latest`, then local Ollama on `http://localhost:11434` without key with `nimble` and Ollama 0.35.0 or later. Note the model and version actually evaluated in the evidence.  
Destinations: Local. The probe verifies the three forms of response for each target, and the [package documentation](../../src/OD.AI/Package.md#guided-decisions) specifies the limits and the interpretation of the binary result.
