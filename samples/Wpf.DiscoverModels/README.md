# Wpf.DiscoverModels

Bind the discover command and display its model catalogue.

Run from the repository root.

```powershell
dotnet run --project samples/Wpf.DiscoverModels -- "<v1-url>"
```

## Prerequisites

Windows with the .NET 10 desktop runtime. Use an OpenAI-compatible server with catalogue support.

## Expected result

Click **Discover models** to populate the list.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WpfSampleHost.cs)
