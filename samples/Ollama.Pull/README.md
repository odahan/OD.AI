# Ollama.Pull

Download one explicitly approved Ollama tag.

Run from the repository root.

```powershell
dotnet run --project samples/Ollama.Pull -- "<engine-url>" "<model:tag>" --apply
```

## Prerequisites

A native Ollama endpoint, such as `http://127.0.0.1:11434/`. Choose a dedicated test tag. This can download or update model files.

## Expected result

The final installed state and whether the intended effect was observed.

## Source

[Program.cs](Program.cs)
