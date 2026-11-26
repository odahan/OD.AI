# Rerank.Documents

Rank candidate documents for one query.

Run from the repository root.

```powershell
dotnet run --project samples/Rerank.Documents -- "<model>"
```

## Prerequisites

Set `COHERE_API_KEY` and supply an available Cohere reranking model.

## Expected result

Document IDs in relevance order with their scores.

## Source

[Program.cs](Program.cs)
