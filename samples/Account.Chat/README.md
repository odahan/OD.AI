# Account.Chat

Send a chat request using an existing account registration.

Run from the repository root.

```powershell
dotnet run --project samples/Account.Chat -- "<account-reference>" "<model>"
```

## Prerequisites

Windows and the sample's DPAPI-protected per-user account vault. Complete [Account.SignIn](../Account.SignIn/README.md) first with the same account reference. Select an available ID using [Account.Catalogue](../Account.Catalogue/README.md).

## Expected result

One text response under the selected account.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WindowsSampleVault.cs)
