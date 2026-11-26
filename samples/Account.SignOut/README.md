# Account.SignOut

Revoke an account registration and clear its local session.

Run from the repository root.

```powershell
dotnet run --project samples/Account.SignOut -- "<account-reference>" --sign-out
```

## Prerequisites

Windows and the sample's DPAPI-protected per-user account vault. Complete [Account.SignIn](../Account.SignIn/README.md) first with the same account reference. This affects the selected sample registration.

## Expected result

Whether the server confirmed revocation.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WindowsSampleVault.cs)
