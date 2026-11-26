# Profiles.StageApiKey

Commit a new profile and store its API key by opaque reference.

Run from the repository root.

```powershell
dotnet run --project samples/Profiles.StageApiKey -- "<profile-file>" "<alias>" "<model>"
```

## Prerequisites

Windows. Use a dedicated file and unused alias. Set `OPENAI_API_KEY` via the environment. The key is saved in the sample's DPAPI vault and no provider request is made.

## Expected result

The saved alias and revision. The JSON file contains a credential reference.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WindowsSampleVault.cs)
