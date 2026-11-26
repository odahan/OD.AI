# Chat.Connection

Check reachability without sending a chat request.

Run from the repository root.

```powershell
dotnet run --project samples/Chat.Connection -- "<v1-url>"
```

## Prerequisites

An OpenAI-compatible server, such as `http://127.0.0.1:1234/v1/`.

## Expected result

`Reachable` or `Unreachable`.

## Source

[Program.cs](Program.cs)
