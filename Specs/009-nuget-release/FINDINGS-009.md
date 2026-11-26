# Findings — LOT-009

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-009-001 — Qualification base

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T21:47:33  
Finding: Qualification consumers will be created in OD.AI. Their proofs will focus on the packages installed from the test feed.  
Evidence: D-005.  
Destinations: Local. The proofs focus on the packages installed in dedicated consumers and isolated caches. [Candidate](CANDIDATE-009.md)

## F-009-002 — Scope and rollback to previous version

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T07:42:00  
Finding: Qualification uses the unchanged archives of LOT-021 for the first distribution core. Both versions retain the profile schema 1. The Ollama and OpenAI profiles of the fixture are readable in both versions. The value `Claude` is specific to the candidate and a restoration of the previous file is necessary to return to the previous version after creating a Claude profile.  
Evidence: [Packages and provenance](CANDIDATE-009.md#scope-and-provenance) · [Profile footprints](../../artifacts/lot-009/reports/profile-hashes.txt).  
Destinations: Local. The recovery procedure is included in the [candidate](CANDIDATE-009.md#installation-and-retrieval).
