# Candidate — OD.AI 1.0.0

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

| Package | SHA-256 |
| --- | --- |
| [OD.AI 1.0.0](../../artifacts/lot-023/feed/OD.AI.1.0.0.nupkg) | `FD68C78DDAED60B6727C6F11232D4505AE170B718D05618FB105DC560A4B1CCE` |
| [OD.AI.Wpf 1.0.0](../../artifacts/lot-023/feed/OD.AI.Wpf.1.0.0.nupkg) | `9CFF83C1FFE0A5510FEAE047B3DBA4D3835A6056D44AC7C13594F2AB57941B9D` |

The [developer guide](../../Docs/DeveloperGuide.html), [license](../../LICENSE), and [release notes](../../RELEASE-NOTES.md) accompany the packages.

## Qualification

- Release build completed with zero warnings and zero errors. All 224 .NET tests and 17 standalone sample checks passed. The sample verification checked the 60-project catalog. [Build](../../artifacts/lot-023/build.txt) · [Tests](../../artifacts/lot-023/tests.txt) · [Samples](../../artifacts/lot-023/samples.txt)
- Two isolated consumers restored the actual packages from a local feed and ran successfully. The WPF consumer resolved core 1.0.0 transitively. Both packaged DLLs matched the Release DLLs by SHA-256. [Consumers](../../artifacts/lot-023/packages.txt) · [Package identity](../../artifacts/lot-023/package-identity.txt)
- The guide check verified the English default, both language switches, 46 local links, and 13 code blocks. The NuGet.org audit reported no known vulnerable direct or transitive dependencies for either package. [Guide check](../../artifacts/lot-023/guide.txt) · [Audit](../../artifacts/lot-023/audit.txt)

## Release acceptance

The candidate is available for the owner's dated acceptance under G-023-003. Package consumers used a local feed. Public publication and installation from NuGet.org remain to be verified.

## Supplemental qualification before NuGet.org

The two package hashes above identify the unchanged `V100` packages used for these checks.

- Windows passed all 236 tests from source and from installed packages (229 core and seven WPF). New fixtures cover Claude HTTP 429, 503 and billing failures, ambiguous streaming termination, TCP fragmentation, and the WPF connection command and modal close during discovery. [Source run](../../artifacts/lot-023/hardening-v100/windows-verified.txt) · [Core package replay](../../artifacts/lot-023/hardening-v100/package-results/OD.AI.Tests.trx) · [WPF package replay](../../artifacts/lot-023/hardening-v100/package-results/OD.AI.Wpf.Tests.final.trx)
- Linux passed all 229 core tests against the installed package with the .NET 10 SDK in a container with external networking disabled. The test verified the restored package hash and used a TCP loopback fixture for fragmented UTF-8 streaming. [Linux package replay](../../artifacts/lot-023/hardening-v100/linux-v100-core.txt)
- The installed core package reached Ollama 0.40.18, discovered the installed `granite4:3b` model and completed a streamed response on a dedicated loopback instance. Live hosted-provider tests still require test access. The hosted HTTP and streaming cases ran against fixtures. [Ollama live probe](../../artifacts/lot-023/hardening-v100/ollama-live.txt)
- Windows Release coverage reached 84.5% of lines and 77.1% of branches in OD.AI, and 92.4% of lines and 75.0% of branches in OD.AI.Wpf. [Coverage report](../../artifacts/lot-023/hardening-v100/windows-verified/36a20ac6-ff47-4388-8dfe-b5f5a1e46ef5/odaha_R15OD_2026-11-27.05_16_43.cobertura.xml)
