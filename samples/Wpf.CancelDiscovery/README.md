# Wpf.CancelDiscovery

Cancel a running editor command with the MVVM cancellation command.

Run from the repository root.

```powershell
dotnet run --project samples/Wpf.CancelDiscovery -- "<v1-url>"
```

## Prerequisites

Windows with the .NET 10 desktop runtime. Use a test endpoint that responds slowly to catalogue requests.

## Expected result

Start discovery then click **Cancel** while the request is pending. The editor shows `Cancelled.`

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WpfSampleHost.cs)
