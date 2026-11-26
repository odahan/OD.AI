# Ollama.Inventory

Read installed and resident inventories.

Run from the repository root.

```powershell
dotnet run --project samples/Ollama.Inventory -- "<engine-url>" "<model:tag>"
```

## Prerequisites

A native Ollama endpoint, such as `http://127.0.0.1:11434/`. The tag only identifies the administration target.

## Expected result

Installed tags and resident tags, with an explicit indication if either inventory is unavailable.

## Source

[Program.cs](Program.cs)
