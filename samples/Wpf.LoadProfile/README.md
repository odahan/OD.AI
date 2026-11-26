# Wpf.LoadProfile

Load a saved profile through a WPF command.

Run from the repository root.

```powershell
dotnet run --project samples/Wpf.LoadProfile -- "<profile-file>" "<alias>"
```

## Prerequisites

Windows with the .NET 10 desktop runtime. Prepare a profile with [Profiles.Save](../Profiles.Save/README.md) or [Wpf.SaveProfile](../Wpf.SaveProfile/README.md).

## Expected result

Click **Load profile** to show the saved model identifier.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WpfSampleHost.cs)
