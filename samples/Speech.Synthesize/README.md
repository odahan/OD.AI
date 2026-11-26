# Speech.Synthesize

Generate an MP3 from a short text.

Run from the repository root.

```powershell
dotnet run --project samples/Speech.Synthesize -- "<model>" "<voice-id>" "<output-path>"
```

## Prerequisites

Set `ELEVENLABS_API_KEY`; use an available synthesis model and voice ID. Choose a dedicated output path.

## Expected result

An MP3 file at the specified path. An existing file is replaced.

## Source

[Program.cs](Program.cs)
