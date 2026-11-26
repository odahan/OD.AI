# Convergence — LOT-021

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-26T05:02:49  
Closed by: Olivier (owner of OD.AI)  
Decision: Acceptance of the convergence in the chat of November 26, 2026.  
Convergence: TOTAL

## Result obtained

The [local candidate `0.4.0-preview.11`](CANDIDATE-021.md) integrates the native Claude provider via the Anthropic version `2026-10-21`. The qualification represents Sonnet 5.5 and Haiku 5.5. The 124 footprints of the packages, the probe, and the logs have been verified. [SHA-256 Manifest](../../artifacts/lot-021/manifest-sha256.txt)

## Differences from active requirements

| Requirement | Satisfaction and evidence |
| --- | --- |
| REQ-021-001 | The Claude target uses the official endpoint, the explicit Anthropic version, the OD.AI profiles, key resolution, and common diagnostics. The probe verifies the paginated catalog, the full chat, and the text stream, as well as refusal, delay, cancellation, and interruption after a fragment. |
| REQ-021-002 | Both models are qualified for validated outputs according to a JSON schema, image and PDF inputs, and function exchanges. The probe verifies the return of signed blocks and calls as well as the results provided by the host, which controls the execution. The guide indicates the formats, options, and modes qualified by target. |

Both requirements are satisfied within the qualification scope by fixtures.

## Essential gate results

Both gates are PASS on the same candidate. The 197 tests and the 13 probe paths succeeded. Olivier validated the path delivered on November 26, 2026. [Gates](GATES-021.md)

## Findings disposition

F-021-001 to F-021-003 are resolved locally. The API version, models, and signed block return modalities are documented. [Findings](FINDINGS-021.md)

## Residual work

The Anthropic path was qualified on simulated responses. Effective access to the models depends on the API account. Qualification of the base from the installed packages falls under LOT-009. The NuGet audit was disabled for the candidate restoration. [Local candidate](CANDIDATE-021.md)

## Closure decision

Olivier accepted the total convergence and the closure of the local candidate `0.4.0-preview.11` by responding "validated" to the closure proposal. The closure is ordinary and total according to SAW 3.2 §7.

## Historical convergences

First convergence of the lot.
