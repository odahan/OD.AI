# Decision.Score

Score a state against ordered levels.

Run from the repository root.

```powershell
dotnet run --project samples/Decision.Score -- "<model>"
```

## Prerequisites

Ollama running locally with a System One decision model, such as `nimble`.

## Expected result

A score on the zero-based scale.

## Source

[Program.cs](Program.cs)
