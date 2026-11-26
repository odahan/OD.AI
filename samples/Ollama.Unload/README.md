# Ollama.Unload

Request expiration for one explicitly approved tag.

Run from the repository root.

```powershell
dotnet run --project samples/Ollama.Unload -- "<engine-url>" "<model:tag>" --apply
```

## Prerequisites

A native Ollama endpoint, such as `http://127.0.0.1:11434/`. Use a dedicated resident tag. Unloading can affect other consumers of the same model.

## Expected result

The observed residence after the unload request.

## Source

[Program.cs](Program.cs)
