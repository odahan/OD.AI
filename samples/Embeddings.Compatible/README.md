# Embeddings.Compatible

Generate a vector through an explicit compatible endpoint.

Run from the repository root.

```powershell
dotnet run --project samples/Embeddings.Compatible -- "<v1-url>" "<model>"
```

## Prerequisites

An anonymous OpenAI-compatible server that exposes embeddings and a supported embedding model.

## Expected result

The number of values in the returned vector.

## Source

[Program.cs](Program.cs)
