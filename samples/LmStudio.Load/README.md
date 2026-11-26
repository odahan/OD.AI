# LmStudio.Load

Load one installed model by its catalogue key.

Run from the repository root.

```powershell
dotnet run --project samples/LmStudio.Load -- "<native-v1-url>" "<model-key>" --apply
```

## Prerequisites

A native LM Studio v1 endpoint, such as `http://127.0.0.1:1234/api/v1/`. Use an installed test model. Loading consumes engine memory.

## Expected result

The acknowledged instance ID and the independent observation.

## Source

[Program.cs](Program.cs)
