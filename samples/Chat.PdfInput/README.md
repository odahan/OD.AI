# Chat.PdfInput

Attach one PDF document to a chat message.

Run from the repository root.

```powershell
dotnet run --project samples/Chat.PdfInput -- "<model>" "<pdf-file>"
```

## Prerequisites

Set `OPENAI_API_KEY` and use the OD.AI-qualified advanced model `gpt-5.4-mini-2026-03-17`. Supply a small local PDF.

## Expected result

A short summary of the document.

## Source

[Program.cs](Program.cs)
