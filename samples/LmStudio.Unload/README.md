# LmStudio.Unload

Unload the exact resident instance supplied by the operator.

Run from the repository root.

```powershell
dotnet run --project samples/LmStudio.Unload -- "<native-v1-url>" "<instance-id>" --apply
```

## Prerequisites

A native LM Studio v1 endpoint, such as `http://127.0.0.1:1234/api/v1/`. Use the ID of a dedicated test instance, not an instance used by another app.

## Expected result

The acknowledged instance ID and the independent observation.

## Source

[Program.cs](Program.cs)
