# Profiles.Load

Read the target and revision of a saved profile.

Run from the repository root.

```powershell
dotnet run --project samples/Profiles.Load -- "<profile-file>" "<alias>"
```

## Prerequisites

A file and alias prepared with [Profiles.Save](../Profiles.Save/README.md).

## Expected result

The persisted alias, model and revision.

## Source

[Program.cs](Program.cs)
