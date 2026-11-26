# Profiles.Update

Update a saved profile using its observed revision.

Run from the repository root.

```powershell
dotnet run --project samples/Profiles.Update -- "<profile-file>" "<alias>" "<model>"
```

## Prerequisites

Use a dedicated sample profile prepared with [Profiles.Save](../Profiles.Save/README.md).

## Expected result

The new revision, or an error if the revision changed before the update.

## Source

[Program.cs](Program.cs)
