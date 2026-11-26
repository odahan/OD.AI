# Convergence — LOT-020

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-26T04:39:25  
Closed by: Olivier (owner of OD.AI)  
Decision: Acceptance of convergence in the chat of November 26, 2026.  
Convergence: TOTAL

## Result obtained

The [local candidate `0.4.0-preview.10`](CANDIDATE-020.md) provides structured outputs, multimodal inputs, and function exchanges via OpenAI Chat Completions and `gpt-5.4-mini-2026-03-17`. The 124 footprints of the packages, probe, and logs have been verified. [SHA-256 Manifest](../../artifacts/lot-020/manifest-sha256.txt)

## Differences from active requirements

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-020-001 | The client requests an output according to a strict JSON schema and validates it locally. Tests cover the rejection of an out-of-schema response and unsupported options. PNG or JPEG image paths and PDF document paths verify the transmission of attachments and the rejection of unsupported formats. |
| REQ-020-002 | The client transmits function definitions and returns their calls via `FunctionCallContent`. The host decides on their execution and provides the result via `FunctionResultContent`. Capabilities are published by target. The probe verifies the full and streaming text chat on official and compatible routes. |

Both requirements are satisfied within the qualification scope by fixtures.

## Essential gate results

Both gates are PASS on the same candidate. The 182 tests and the eight probe paths succeeded. Olivier validated the path delivered on November 26, 2026. [Gates](GATES-020.md)

## Findings disposition

Findings F-020-001 to F-020-003 are resolved locally. The contract distinguishes structured chat from guided decision and documents the target, formats, and validation and execution limits. [Findings](FINDINGS-020.md)

## Residual work

The OpenAI path was qualified on simulated responses. Effective access to the model depends on the API account. Qualification of the base from the installed packages falls under LOT-009. The NuGet audit was disabled for the candidate compilation. [Compilation Log](../../artifacts/lot-020/build.txt)

## Closure decision

Olivier accepted the total convergence and the closure of the local candidate `0.4.0-preview.10` by responding "validated" to the closure proposal. The closure is ordinary and total according to SAW 3.2 §7.

## Historical convergences

First convergence of the lot.
