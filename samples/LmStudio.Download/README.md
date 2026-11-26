# LmStudio.Download

Start a download from one explicit source.

Run from the repository root.

```powershell
dotnet run --project samples/LmStudio.Download -- "<native-v1-url>" "<catalogue-id-or-hugging-face-repo>" --apply
```

## Prerequisites

A native LM Studio v1 endpoint, such as `http://127.0.0.1:1234/api/v1/`. Use a small dedicated model source. The engine can continue downloading after the app exits.

## Expected result

The server state and job ID. Pass the ID to [LmStudio.DownloadStatus](../LmStudio.DownloadStatus/README.md).

## Source

[Program.cs](Program.cs)
