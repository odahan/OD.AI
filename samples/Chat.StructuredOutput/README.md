# Chat.StructuredOutput

Request and validate one JSON object against a schema.

Run from the repository root.

```powershell
dotnet run --project samples/Chat.StructuredOutput -- "<model>"
```

## Prerequisites

Set `OPENAI_API_KEY` and use the OD.AI-qualified advanced model `gpt-5.4-mini-2026-03-17`.

## Expected result

A JSON object with a single `answer` string.

## Source

[Program.cs](Program.cs)
