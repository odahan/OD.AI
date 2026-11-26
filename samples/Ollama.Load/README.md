# Ollama.Load

Load one installed tag with a requested context length.

Run from the repository root.

```powershell
dotnet run --project samples/Ollama.Load -- "<engine-url>" "<model:tag>" --apply
```

## Prerequisites

A native Ollama endpoint, such as `http://127.0.0.1:11434/`. Use an installed test model. Loading consumes engine memory.

## Expected result

The observed residence for the exact tag.

## Source

[Program.cs](Program.cs)
