# Convergence — LOT-008

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-26T22:16:55  
Closed by: Olivier (owner of OD.AI)  
Decision: Olivier accepted total convergence and closure on November 26, 2026.  
Convergence: TOTAL

## Result obtained

The local candidate `0.4.0-preview.13` provides the compatible chat path and native administration client v1. The package DLL matches that of the probes. The ten fingerprints of the [SHA-256 manifest](../../artifacts/lot-008/manifest-sha256.txt) were re-verified. [Candidate file](CANDIDATE-008.md)

## Differences from active requirements

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-008-001 | Discovery, explicit model and destination, full response and streaming verified with Bionic 1.2.3+7 and LM Studio 0.4.29+2. The matrix indicates proven access modes and the scope of observations on tools and structured JSON. |
| REQ-008-002 | The inventory distinguishes installed models from loaded instances. The download job uses an explicit source and identifier. The probe on classic LM Studio followed the download up to 20,999,716 bytes, waited for model visibility in the catalog, and verified loading then unloading by exact identifier. A second client confirms the states. |
| REQ-008-003 | Native settings are distinct from generation parameters. The 128-token context was observed on classic LM Studio. Batch size and KV cache settings were observed with LFM3 on Bionic. The matrix and records distinguish global memory observations from non-exposed per-instance data. |
| REQ-008-004 | Fixtures cover access and authorization refusals, lack of fallback, and identifier control, including with multiple instances of the same model. The reversible probe left All-MiniLM-L6-v2 installed without residency and preserved Qwen, which responded after the test. |

## Essential gate results

G-008-001 and G-008-002 are `PASS` on candidate `0.4.0-preview.13`. The 224 .NET tests and the nine extended chat paths pass. Olivier validated the test he followed live in LM Studio. [Gates](GATES-008.md) · [Residence Cycle](../../artifacts/lot-008/live-residence.txt)

## Findings disposition

The eight findings are resolved locally. The compatible reader accepts an empty `tool_calls` array. The probe recognizes that status `completed` can precede model indexing. Capacity and memory differences are documented in the matrix. [Findings](FINDINGS-008.md) · [Matrix](CANDIDATE-008.md#qualification-matrix)

## Residual work

Real engine evidence covers the versions, models, and parameters identified in the matrix. Token access is covered by fixtures. Package publication is a separate distribution decision.

## Closure decision

Olivier accepted the total convergence of local candidate 0.4.0-preview.13 and the lot closure by responding "validated" to the closure proposal.

## Historical convergences

First lot convergence.
