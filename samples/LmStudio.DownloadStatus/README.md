# LmStudio.DownloadStatus

Read one point-in-time download job status.

Run from the repository root.

```powershell
dotnet run --project samples/LmStudio.DownloadStatus -- "<native-v1-url>" "<job-id>"
```

## Prerequisites

A native LM Studio v1 endpoint, such as `http://127.0.0.1:1234/api/v1/`. Use a job ID obtained from [LmStudio.Download](../LmStudio.Download/README.md) or an existing test job.

## Expected result

The job state and available byte counters.

## Source

[Program.cs](Program.cs)
