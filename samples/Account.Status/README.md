# Account.Status

Read the local authorization state for one account reference.

Run from the repository root.

```powershell
dotnet run --project samples/Account.Status -- "<account-reference>"
```

## Prerequisites

Windows and the sample's DPAPI-protected per-user account vault. No live sign-in is required.

## Expected result

`Disconnected`, `PermissionRequired` or `Authorized`.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WindowsSampleVault.cs)
