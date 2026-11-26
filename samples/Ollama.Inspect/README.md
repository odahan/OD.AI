# Ollama.Inspect

Inspect the state and metadata of a specific tag.

Run from the repository root.

```powershell
dotnet run --project samples/Ollama.Inspect -- "<engine-url>" "<model:tag>"
```

## Prerequisites

A native Ollama endpoint, such as `http://127.0.0.1:11434/`. Use an explicit tag.

## Expected result

Installed and resident states, plus any reported capabilities.

## Source

[Program.cs](Program.cs)
