# LmStudio.Inventory

Read installed models and exact resident instance IDs.

Run from the repository root.

```powershell
dotnet run --project samples/LmStudio.Inventory -- "<native-v1-url>"
```

## Prerequisites

A native LM Studio v1 endpoint, such as `http://127.0.0.1:1234/api/v1/`.

## Expected result

One line per installed model with its current instance IDs.

## Source

[Program.cs](Program.cs)
