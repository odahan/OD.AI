# Account.SignIn

Launch the provider sign-in flow explicitly.

Run from the repository root.

```powershell
dotnet run --project samples/Account.SignIn -- "<account-reference>" --sign-in
```

## Prerequisites

Windows and the sample's DPAPI-protected per-user account vault. Run this open-source sample only with an eligible account and the intended application identity. It opens a browser and stores the registration for this reference.

## Expected result

The authorization state once the browser flow completes.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WindowsSampleVault.cs)
