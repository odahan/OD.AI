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
