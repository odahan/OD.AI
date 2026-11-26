# Local candidate of LOT-018

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified Result

The [local feed](../../artifacts/lot-018/feed) contains `OD.AI` and `OD.AI.Wpf` in version `0.4.0-preview.8`. The 123 fingerprints of the [SHA-256 manifest](../../artifacts/lot-018/manifest-sha256.txt) were verified. The probe executes the same OD.AI library as the one included in the package.

## Exercised Contract

- **REQ-018-001.** `SpeechTranscriber` and `SpeechSynthesizer` are acquired by explicit target, alias memory or persistent profile. The public OD.AI contract allows consumers to compile with their usual diagnostics. The host's key resolver is called upon sending.
- **REQ-018-002.** The transcription reads a WAV until the end of the flow and can accept an ISO 639 language code. The result contains the text and the returned language. The synthesis uses an explicit voice identifier and returns the bytes of an MP3 in memory. Tests cover the rejection of an invalid input or response, unavailable voice, preservation of the WAV flow, and cancellation during the reading of both responses.

| Operation | Represented Destination | Fixture Model | Format and Access |
| --- | --- | --- | --- |
| Transcription | `https://api.elevenlabs.io/v1/speech-to-text` | `scribe_v3` | WAV PCM mono, 16 kHz and dummy API key |
| Synthesis | `https://api.elevenlabs.io/v1/text-to-speech/{voice_id}` | `eleven_multilingual_v2` | MP3, 44.1 kHz at 128 kbit/s, dummy voice and API key |

Remote responses are simulated. The [WAV fixtures](../../tests/OD.AI.Tests/SpeechFixtures/recording.wav) and [MP3](../../tests/OD.AI.Tests/SpeechFixtures/synthesis.mp3) contain a generated tone. The probe verifies transport and restitution, and effective access to models and voices depends on the host account. [Transcription API](https://elevenlabs.io/docs/api-reference/speech-to-text/convert) · [Synthesis API](https://elevenlabs.io/docs/api-reference/text-to-speech/convert) · [Example and Limits](../../src/OD.AI/Package.md#speech-transcription-and-synthesis).

## Autonomous qualification

The Release compilation succeeded. NuGet issued `NU1900` warnings related to the unavailability of its audit index. The 148 tests (144 core, including 11 for audio, and 4 WPF) and the nine probe paths succeeded. [Build](../../artifacts/lot-018/build.txt) · [Tests](../../artifacts/lot-018/test.txt) · [Probe](../../artifacts/lot-018/probe.txt) · [Probe Sources](../../tests/OD.AI.SpeechProbe/Program.cs).

To evaluate **G-018-002**, run the command below and consult the example as well as the limits of the audio contract in the package documentation.

```powershell
dotnet artifacts/lot-018/speech-probe/OD.AI.SpeechProbe.dll
```
