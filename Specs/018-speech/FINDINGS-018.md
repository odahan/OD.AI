# Findings — LOT-018

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-018-001 — Initial qualification point

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T23:37:44  
Finding: The voice abstractions are exposed by Microsoft.Extensions.AI. The stability of their signatures and the shape of the public contract are to be qualified. [Microsoft Documentation](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai).  
Destinations: Local. The diagnostic verification is recorded in F-018-003.

## F-018-002 — .NET Interfaces and first audio target

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T03:52:03  
Finding: The `Microsoft.Extensions.AI.Abstractions` 10.8.3 package referenced by OD.AI contains `ISpeechToTextClient` and `ITextToSpeechClient`. The Microsoft documentation notes the experimental nature of these interfaces. Verify annotations and signatures at compilation on the project version before fixing the public surface.  
Evidence: Local XML documentation of package 10.8.3 · [Microsoft.Extensions.AI Transcription](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.ispeechtotextclient) · [Microsoft.Extensions.AI Synthesis](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.itexttospeechclient). Olivier validated the launch and the initial target in the chat on November 26, 2026.  
Impact: Retain ElevenLabs as the first qualification target for both operations, with an API key provided by the host. Prepare a synthetic WAV recording for Scribe v3 on `POST /v1/speech-to-text`, with automatic or explicit language. For `POST /v1/text-to-speech/{voice_id}`, prepare an MP3 response `mp3_44100_128` with `eleven_multilingual_v2` and an explicit voice identifier. This synthesis model does not support the explicit language parameter. Verify formats, stream ownership, unavailable voice, and cancellation. [ElevenLabs Transcription](https://elevenlabs.io/docs/api-reference/speech-to-text/convert) · [Transcription Formats](https://elevenlabs.io/docs/overview/capabilities/speech-to-text) · [ElevenLabs Synthesis](https://elevenlabs.io/docs/api-reference/text-to-speech/convert).  
Destinations: Local. The formats, access, and limits of the ElevenLabs qualification are listed in the [candidate](CANDIDATE-018.md).

## F-018-003 — Confirmed experimental diagnostic on the project version

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T03:55:07  
Finding: In `Microsoft.Extensions.AI.Abstractions` 10.8.3, the `ISpeechToTextClient` and `ITextToSpeechClient` interfaces both carry the `Experimental("MEAI001")` attribute. Full transcription accepts a stream and full synthesis accepts a string. Each interface also exposes an asynchronous stream method.  
Evidence: Reflection on the .NET 10 assembly referenced by OD.AI, then compilation of a minimal .NET 10 consumer. Both interfaces trigger the `MEAI001` error, and compilation succeeds when this diagnostic is disabled in the test project.  
Impact: Favor a public OD.AI surface for transcription and synthesis so that consumers can compile with standard diagnostics. Re-examine the exposure of Microsoft interfaces once they stabilize.  
Destinations: Local. The public surface of this candidate uses `SpeechTranscriber` and `SpeechSynthesizer`. The [package guide](../../src/OD.AI/Package.md#speech-transcription-and-synthesis) uses these types.
