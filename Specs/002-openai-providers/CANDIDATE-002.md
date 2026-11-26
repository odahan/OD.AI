# Candidate evidence — LOT-002

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Evaluated result

- [OD.AI 0.2.0-preview.1](../../artifacts/lot-002/feed/OD.AI.0.2.0-preview.1.nupkg) on the local feed. SHA-256 `1E8216E86F3D30829793E7D3A575BA313200399FD7AD6C0E4EB1711476BFFD36`.
- Binary `lib/net10.0/OD.AI.dll`, SHA-256 `98BB426A6E2E722BF07AD9EFCB8067000E4A02E66E4E365CDA33E98184F8249C`. The binary is identical in the NuGet, the tests, and the installed consumer.
- SDK 10.0.204, `net10.0`, C# 14. Versions resolved on the consumer side: Microsoft.Extensions.AI.Abstractions/10.8.3, OllamaSharp/5.4.30, OpenAI/2.12.0, System.ClientModel/1.14.0.
- [Source Manifest](../../artifacts/lot-002/source.sha256), 33 files verified by fingerprint. [Documentation included in the NuGet](../../src/OD.AI/Package.md).

## Proofs by path

| Path | Proofs |
| --- | --- |
| Official OpenAI API | Contractual tests with dummy keys and instrumented transport. Official origin, path `/v1/chat/completions`, and authentication verified. Explicit model, options, errors, and SSE streams qualified by fixtures. |
| API compatible | Basic tests with sub-path, unauthenticated mode, and connection-based key resolution. The installed NuGet probe qualifies these two modes on a simulated loopback server and proves that an authenticated redirection to a second server does not reach it. |
| Catalog and capabilities | Reachability controlled by HEAD, distinct from the catalog. Successful empty list, unavailable catalog, and distinct errors. Options inapplicable to this adapter are refused, and the provenance of capabilities distinguishes route contract and deployment support. |
| Streaming and diagnostics | Valid or truncated termination cases, interruption by the caller or timeout, quota during stream, HTTP errors, and events without sensitive content. Attempts are counted by duplicates. |
| Ollama Regression | The 22 tests of LOT-001 run with the new tests on the same binary. The closed NuGet of LOT-001 retains its footprint. |

[TRX Results](../../artifacts/lot-002/lot-002.trx) and [test log](../../artifacts/lot-002/tests.log): 46 tests passed. [Installation](../../artifacts/lot-002/consumer-restore.log), [compilation](../../artifacts/lot-002/consumer-build.log), and [consumer probe](../../artifacts/lot-002/package-smoke.log). Consumer compilation with zero warnings and zero errors. No real service or real account was used in these proofs.

## Review for G-002-004

The "OpenAI API and compatible services" section of the [guide](../../src/OD.AI/Package.md) presents official access with a host-provided resolver, the configuration of an anonymous compatible endpoint, and the activation of compatible mode by key. The following table explicits optional discovery, model input, identified generation fields, and the limits of this qualification. The human verdict concerns the clarity of these choices and examples for the identified candidate.
