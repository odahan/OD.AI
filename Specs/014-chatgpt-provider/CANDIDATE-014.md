# Local candidate for LOT-014

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified result

The two `OD.AI` and `OD.AI.Wpf` packages are available in version `0.4.0-preview.2` in the [local feed](../../artifacts/lot-014/feed). The [SHA-256 manifest](../../artifacts/lot-014/manifest-sha256.txt) identifies the packages and all published files of the qualification program. The `OD.AI.dll` used by this program has the same footprint as the NuGet assembly.

Compared to `0.4.0-preview.1`, `IChatGptAccountVault` requests an asynchronous lock per application and account reference from the host. The vault coordinates its instances and the processes sharing the storage. OD.AI keeps the lock during reading, renewal, and backup. The test forces a contention between two vault instances on the same dummy storage and verifies a single renewal. [OpenAI renewal contract](https://developers.openai.com/siwc/token-sharing-open-source/profiles-and-sessions#refreshing-tokens).

## Autonomous qualification

The [Windows qualification program](../../artifacts/lot-014/account-probe/OD.AI.AccountProbe.exe) runs with .NET 10 from its publication folder. It reuses the OD.AI suite assertions and executes six scenarios. The authorization loop uses a signed synthetic identity, a local callback, and doubles for the browser, the vault, and the HTTP responses. The complete path covers authorization, rotation, catalog, terminal response, and logout. The evidence pertains to the synthetic path. [Program sources](../../tests/OD.AI.AccountProbe/Program.cs) · [Probe log](../../artifacts/lot-014/probe.txt).

The Release compilation succeeds without warnings. The 75 core tests and the three WPF tests pass. [Compilation](../../artifacts/lot-014/build.txt) · [Tests](../../artifacts/lot-014/test.txt) · [Publication](../../artifacts/lot-014/publish.txt).
