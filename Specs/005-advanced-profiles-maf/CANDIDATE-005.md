# Local candidate for LOT-005

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified Result

The OD.AI and OD.AI.Wpf `0.4.0-preview.3` packages are available on the [local feed](../../artifacts/lot-005/feed). The [SHA-256 manifest](../../artifacts/lot-005/manifest-sha256.txt) identifies these packages and the qualification program files. The OD.AI and OD.AI.Wpf assemblies loaded by the probe are compared to those in the feed.

## MAF and WPF Qualification

The [Windows qualification program](../../artifacts/lot-005/maf-probe/OD.AI.MafProbe.exe) runs with the .NET 10 desktop runtime. It reuses the fixtures and assertions from the OD.AI and WPF suites. The MAF consumer is compiled with `Microsoft.Agents.AI` `1.22.0`. Complete and progressive calls pass through `ChatClientAgent` with the standard `IChatClient` client and a double transport. [Microsoft Documentation](https://learn.microsoft.com/en-us/dotnet/api/microsoft.agents.ai.chatclientagent).

The scenarios cover a flow that maintains its target during its profile modification, simultaneous execution on the new revision, refusal of an inconsistent profile, the three capacity states, cancellation, release of the client by its owner, and early termination. The WPF tests use a dispatcher and a local loop server to verify the profile choice and error purging. The cases use only synthetic profiles and responses.

[Probe sources](../../tests/OD.AI.MafProbe/Program.cs) · [Compilation](../../artifacts/lot-005/build.txt) · [Tests](../../artifacts/lot-005/test.txt) · [Probe result](../../artifacts/lot-005/probe.txt).
