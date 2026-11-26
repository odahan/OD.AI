# Chat.ToolCall

Read one function call proposed by the model.

Run from the repository root.

```powershell
dotnet run --project samples/Chat.ToolCall -- "<model>"
```

## Prerequisites

Set `OPENAI_API_KEY` and use the OD.AI-qualified advanced model `gpt-5.4-mini-2026-03-17`.

## Expected result

The tool name, call ID and parsed arguments. The app performs no tool action.

## Source

[Program.cs](Program.cs)
