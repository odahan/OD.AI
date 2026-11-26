# Chat.Compatible

Chat on an explicit OpenAI-compatible server.

Run from the repository root.

```powershell
dotnet run --project samples/Chat.Compatible -- "<v1-url>" "<model>"
```

## Prerequisites

An anonymous OpenAI-compatible endpoint such as LM Studio on `http://127.0.0.1:1234/v1/` and a served model.

## Expected result

A text response from the specified destination.

## Source

[Program.cs](Program.cs)
