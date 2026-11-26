# Wpf.SaveProfile

Save a new file-backed profile through a WPF command.

Run from the repository root.

```powershell
dotnet run --project samples/Wpf.SaveProfile -- "<profile-file>" "<alias>" "<model>"
```

## Prerequisites

Windows with the .NET 10 desktop runtime. Use a sample profile file and a new alias. No server is required.

## Expected result

Click **Save profile** to write the chosen model and alias.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WpfSampleHost.cs)
