# Account.Catalogue

Read the catalogue tied to a signed-in account.

Run from the repository root.

```powershell
dotnet run --project samples/Account.Catalogue -- "<account-reference>"
```

## Prerequisites

Windows and the sample's DPAPI-protected per-user account vault. Complete [Account.SignIn](../Account.SignIn/README.md) first with the same account reference.

## Expected result

The available exact model IDs for the selected account.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WindowsSampleVault.cs)
