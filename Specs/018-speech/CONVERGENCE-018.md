# Convergence — LOT-018

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-26T04:13:14  
Closed by: Olivier (owner of OD.AI)  
Decision: Acceptance of the convergence in the chat on November 26, 2026.  
Convergence: TOTAL

## Result obtained

The [local candidate `0.4.0-preview.8`](CANDIDATE-018.md) provides WAV transcription and MP3 synthesis via ElevenLabs. The 123 footprints of the packages, probe, and logs have been verified. [SHA-256 Manifest](../../artifacts/lot-018/manifest-sha256.txt)

## Differences from active requirements

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-018-001 | The candidate exposes `SpeechTranscriber` and `SpeechSynthesizer`. These clients are acquired by explicit target, alias memory or persistent profile. The paths use the public OD.AI contract since the Microsoft.Extensions.AI 10.8.3 interfaces remain experimental. |
| REQ-018-002 | The paths document the WAV, the MP3, the choice of language and voice, stream ownership, and limits per target. The tests cover invalid input or response, unavailable voice, and cancellation of both operations. |

Both requirements are satisfied within the qualification scope by fixtures.

## Essential gate results

G-018-001 and G-018-002 are PASS on the same candidate. The 148 tests and the nine probe paths succeeded. Olivier validated the path delivered on November 26, 2026. [Gates](GATES-018.md)

## Findings disposition

F-018-001 to F-018-003 are resolved locally. The verification of `MEAI001`, formats, and access conditions to ElevenLabs are documented. [Findings](FINDINGS-018.md)

## Residual work

The ElevenLabs path was qualified with simulated responses. The qualification of the core from the installed packages falls under LOT-009. The Release compilation succeeded and NuGet reported the unavailability of its audit index. [Build Log](../../artifacts/lot-018/build.txt)

## Closure decision

Olivier accepted the total convergence and the closure of the local candidate `0.4.0-preview.8` by responding "validated" to the closure proposal. The closure is ordinary and total according to SAW 3.2 §7.

## Historical convergences

First convergence of the lot.
