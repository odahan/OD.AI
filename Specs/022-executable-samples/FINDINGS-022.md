# Findings — LOT-022

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-022-001 — Version of existing demonstrations

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T22:44:51  
Finding: OllamaCli and GraniteTranslate depended on the experimental package 0.1.0-preview.1.  
Evidence: Both projects integrated the solution with references to the current OD.AI project, like the new examples. The Release compilation covers them.  
Destinations: Local. Both demonstrations are accessible in a separate section of the index.
