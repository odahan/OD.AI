# Findings — LOT-005

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-005-001 — Qualification base

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T21:47:33  
Finding: The selected MAF version and the characteristics of the dedicated consumer will be identified at startup.  
Evidence: D-005.  
Destinations: CANDIDATE-005 and G-005-002. The dedicated consumer takes over `Microsoft.Agents.AI` `1.22.0`, the core suite version, and reuses local fixtures.

## F-005-002 — Consistency of the profile returned by a custom store

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T22:53:24  
Finding: A failing IChatProfileStore could return a target associated with an alias different from the requested alias. Verify the exact alias and the positive revision before acquiring a client or using the revision preceding a key rotation.  
Evidence: Tests inject a divergent alias and a null revision, then verify the InvalidProfileStore refusal before any transport access.  
Destinations: G-005-001 and candidate `0.4.0-preview.3`.
