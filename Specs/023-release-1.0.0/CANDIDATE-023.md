# Candidate — OD.AI 1.0.0

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

| Package | SHA-256 |
| --- | --- |
| [OD.AI 1.0.0](../../artifacts/lot-023/feed/OD.AI.1.0.0.nupkg) | `FD68C78DDAED60B6727C6F11232D4505AE170B718D05618FB105DC560A4B1CCE` |
| [OD.AI.Wpf 1.0.0](../../artifacts/lot-023/feed/OD.AI.Wpf.1.0.0.nupkg) | `9CFF83C1FFE0A5510FEAE047B3DBA4D3835A6056D44AC7C13594F2AB57941B9D` |

The [developer guide for the qualified candidate](https://github.com/odahan/OD.AI/blob/661c1e9/Docs/DeveloperGuide.html), [license](../../LICENSE), and [release notes](../../RELEASE-NOTES.md) accompany the packages. The [developer guide index](../../Docs/DeveloperGuide.html) links to the guides maintained with the packages.

## Qualification

- Release build completed with zero warnings and zero errors. All 224 .NET tests and 17 standalone sample checks passed. The sample verification checked the 60-project catalog. [Build](../../artifacts/lot-023/build.txt) · [Tests](../../artifacts/lot-023/tests.txt) · [Samples](../../artifacts/lot-023/samples.txt)
- Two isolated consumers restored the actual packages from a local feed and ran successfully. The WPF consumer resolved core 1.0.0 transitively. Both packaged DLLs matched the Release DLLs by SHA-256. [Consumers](../../artifacts/lot-023/packages.txt) · [Package identity](../../artifacts/lot-023/package-identity.txt)
- The guide check verified the English default, both language switches, 46 local links, and 13 code blocks. The NuGet.org audit reported no known vulnerable direct or transitive dependencies for either package. [Guide check](../../artifacts/lot-023/guide.txt) · [Audit](../../artifacts/lot-023/audit.txt)

## Release acceptance

Olivier Dahan authorized GitHub publication of candidate `661c1e9` on 2026-11-26. It was published as [V100](https://github.com/odahan/OD.AI/releases/tag/V100). The 1.0.0 installation evidence below concerns the local feed and package replay. The public NuGet indexes list versions 1.0.1 through 1.0.3 for both packages. [G-023-003](GATES-023.md#g-023-003--acceptance-of-the-release-candidate) · [OD.AI index](https://api.nuget.org/v3-flatcontainer/od.ai/index.json) · [OD.AI.Wpf index](https://api.nuget.org/v3-flatcontainer/od.ai.wpf/index.json).

## Supplemental qualification before NuGet.org

The two package hashes above identify the unchanged `V100` packages used for these checks.

- Windows passed all 236 tests from source and from installed packages (229 core and seven WPF). New fixtures cover Claude HTTP 429, 503 and billing failures, ambiguous streaming termination, TCP fragmentation, and the WPF connection command and modal close during discovery. [Source run](../../artifacts/lot-023/hardening-v100/windows-verified.txt) · [Core package replay](../../artifacts/lot-023/hardening-v100/package-results/OD.AI.Tests.trx) · [WPF package replay](../../artifacts/lot-023/hardening-v100/package-results/OD.AI.Wpf.Tests.final.trx)
- Linux passed all 229 core tests against the installed package with the .NET 10 SDK in a container with external networking disabled. The test verified the restored package hash and used a TCP loopback fixture for fragmented UTF-8 streaming. [Linux package replay](../../artifacts/lot-023/hardening-v100/linux-v100-core.txt)
- The installed core package reached Ollama 0.40.18, discovered the installed `granite4:3b` model and completed a streamed response on a dedicated loopback instance. Live hosted-provider tests still require test access. The hosted HTTP and streaming cases ran against fixtures. [Ollama live probe](../../artifacts/lot-023/hardening-v100/ollama-live.txt)
- Windows Release coverage reached 84.5% of lines and 77.1% of branches in OD.AI, and 92.4% of lines and 75.0% of branches in OD.AI.Wpf. [Coverage report](../../artifacts/lot-023/hardening-v100/windows-verified/36a20ac6-ff47-4388-8dfe-b5f5a1e46ef5/odaha_R15OD_2026-11-27.05_16_43.cobertura.xml)

## Subsequent patch releases

Record 1.0.x patch releases in this follow-up. The original 1.0.0 qualification and gate verdicts apply to the candidate identified above.

| Version and GitHub release | Release commit | Recorded qualification |
| --- | --- | --- |
| [1.0.1](https://github.com/odahan/OD.AI/releases/tag/V101) | `ec7ccce` | 236 tests and standalone consumers of both packages. [History](../../HISTORY.md#2026-11-27t052425--odai-101-release-packaging). |
| [1.0.2](https://github.com/odahan/OD.AI/releases/tag/V102) | `c9cd4d8` | 244 tests and eight synthetic account probe checks. [History](../../HISTORY.md#2026-11-28t033655--odai-102-release-qualification). |
| [1.0.3](https://github.com/odahan/OD.AI/releases/tag/V103) | `5aa462e` | 249 tests. [History](../../HISTORY.md#2026-11-28t072721--odai-103-release-qualification). |
| [1.0.4](https://github.com/odahan/OD.AI/tree/V104) | `606450e` | 315 tests, 17 sample checks, and both packages exercised in isolated consumers from the local and public feeds. [GitHub publication](../../HISTORY.md#2026-12-08t224045--odai-104-github-tag-published) · [NuGet.org verification](../../HISTORY.md#2026-12-09t123304--odai-104-nugetorg-distribution-verified). |

### Release record checklist

1. Identify the candidate by version and commit. Record the Release build, tests, and package qualification results. Link the owner's publication authorization and identify the intended channels.
2. After publication, verify the GitHub tag and release against the candidate. Verify each package on NuGet.org when it is an authorized channel. Record pending or failed publication separately for each channel.
3. Add a dated entry to [HISTORY.md](../../HISTORY.md) with the verification outcome and the evidence. Add the version, tag, commit, and history link to the patch release table above. Keep customer-facing changes in [RELEASE-NOTES.md](../../RELEASE-NOTES.md).
4. Update [Release tracking in STATUS.md](../../STATUS.md#release-tracking) with the latest verified release and any pending channels. Reconcile the source follow-up so it distinguishes shipped fixes from work awaiting the next candidate.
