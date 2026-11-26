# Profiles.OpenClient

Acquire a chat client from a saved alias.

Run from the repository root.

```powershell
dotnet run --project samples/Profiles.OpenClient -- "<profile-file>" "<alias>"
```

## Prerequisites

A sample profile prepared with [Profiles.Save](../Profiles.Save/README.md). No server is needed for acquisition.

## Expected result

`Client acquired from persistent profile.`

## Source

[Program.cs](Program.cs)
