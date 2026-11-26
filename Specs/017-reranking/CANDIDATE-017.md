# Local candidate of LOT-017

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified Result

The [local feed](../../artifacts/lot-017/feed) contains the `OD.AI` and `OD.AI.Wpf` packages in version `0.4.0-preview.7`. The [SHA-256 manifest](../../artifacts/lot-017/manifest-sha256.txt) identifies the packages, the probe, and the logs. The 123 fingerprints were verified. The OD.AI library executed by the probe has the same fingerprint as that of the package.

## Exercised Contract

- **REQ-017-001.** `RerankClient` is acquired by explicit target, memory alias, or persistent profile. It receives the request, the documents equipped with unique identifiers, and an optional limit. The key is resolved upon sending.
- **REQ-017-002.** The response returns the original identifiers and the observed scores in the provider's order. Tests cover the limit, the empty list, repeated candidate identifiers, invalid or repeated indices, invalid scores, provider refusal, and cancellation.

The represented target is Cohere Rerank v2 on `https://api.cohere.com/v2/rerank`, with the `rerank-v5.0-fast` model and a dummy API key. The probe exercises the complete OD.AI path with a simulated transport. Effective access to the service and the model depends on the host account. [Cohere Contract](https://docs.cohere.com/v2/reference/rerank) · [Example and Limits](../../src/OD.AI/Package.md#document-reranking).

## Autonomous qualification

The Release compilation succeeded. NuGet displayed `NU1900` warnings related to the unavailability of its audit index. The 137 tests (133 core, including 17 for reranking, and 4 WPF) and the seven probe paths succeeded. [Compilation](../../artifacts/lot-017/build.txt) · [Tests](../../artifacts/lot-017/test.txt) · [Probe](../../artifacts/lot-017/probe.txt) · [Probe Sources](../../tests/OD.AI.RerankProbe/Program.cs).

To evaluate **G-017-002**, run the command below from the root and consult the example as well as the target limits in the package documentation.

```powershell
dotnet artifacts/lot-017/rerank-probe/OD.AI.RerankProbe.dll
```
