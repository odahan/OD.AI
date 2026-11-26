# Speech.Transcribe

Transcribe one WAV recording.

Run from the repository root.

```powershell
dotnet run --project samples/Speech.Transcribe -- "<model>" "<wav-file>"
```

## Prerequisites

Set `ELEVENLABS_API_KEY`; use an available transcription model such as `scribe_v3` and a WAV file.

## Expected result

The transcript is printed to the console.

## Source

[Program.cs](Program.cs)
