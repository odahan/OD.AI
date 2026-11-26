# Images.Generate

Generate one image and write its encoded bytes.

Run from the repository root.

```powershell
dotnet run --project samples/Images.Generate -- "<model>" "<output-path>"
```

## Prerequisites

Set `OPENAI_API_KEY` in the environment and use a model available to the API key. Use the supported image model `gpt-image-2.6-flare` and a dedicated output path.

## Expected result

A PNG file at the specified path. An existing file is replaced.

## Source

[Program.cs](Program.cs)
