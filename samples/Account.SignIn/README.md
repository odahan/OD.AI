# Account.SignIn

Launch the provider sign-in flow explicitly.

Run from the repository root.

```powershell
dotnet run --project samples/Account.SignIn -- "<account-reference>" --sign-in
```

## Prerequisites

Windows and a DPAPI-protected per-user vault. This project is an integration template. The license of OD.AI does not make this sample an eligible open-source host. To test a live account flow, adapt the source in your own eligible application and configure its own registration and account vault.

## Expected result

The package refuses account-mode operations in this sample. In an independently eligible and configured host, the operation runs under that host registration.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WindowsSampleVault.cs)
