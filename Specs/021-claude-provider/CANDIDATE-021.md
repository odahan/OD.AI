# Local candidate of LOT-021

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified result

The [local stream](../../artifacts/lot-021/feed) contains `OD.AI` and `OD.AI.Wpf` in version `0.4.0-preview.11`. The 124 fingerprints were verified and the probe's OD.AI library is identical to that of the package. [SHA-256 Manifest](../../artifacts/lot-021/manifest-sha256.txt)

## Exercised contract

The `ChatProvider.Claude` provider targets `https://api.anthropic.com/` at native version `2026-10-21`. The connector selects the requested model and resolves the host key upon sending. The fixtures represent Sonnet 5.5 (`claude-sonnet-5-5`) and Haiku 5.5 (`claude-haiku-5-5`). The qualification uses a dummy key and simulated responses. Effective access depends on the API account. [Anthropic Versions](https://platform.claude.com/docs/en/api/versioning) · [Claude Models](https://platform.claude.com/docs/en/models/overview).

| Requirement | Qualified path |
| --- | --- |
| REQ-021-001 | The `GET /v1/models` catalog follows the pagination cursor and preserves labels. The `POST /v1/messages` chat accepts direct targets and profiles, and works in full response or text stream. The tests cover a refusal, an SSE error, delay, cancellation, missing key, and interruption after a fragment. |
| REQ-021-002 | Both models exercise outputs with JSON schema, image and PDF inputs, and functions via OD.AI contracts. The tool paths return signed blocks and associate host results with calls. The host decides on the execution. Unsupported options and formats are explicitly rejected. |

The tests use a PNG image for Sonnet and a JPEG image for Haiku, as well as a synthetic PDF for each model. The [package guide](../../src/OD.AI/Package.md#native-claude) specifies the formats, the JSON Schema subset, profile preparation, and streaming response limits.

## Autonomous qualification

The Release compilation succeeded without errors or warnings. The NuGet audit was disabled for the candidate restoration. The 197 tests (192 core including 14 for Claude, and 5 WPF) and the 13 probe paths succeeded. The WPF test specifically verifies the selection of key authentication for a Claude profile. [Compilation](../../artifacts/lot-021/build.txt) · [Tests](../../artifacts/lot-021/test.txt) · [Probe](../../artifacts/lot-021/probe.txt) · [Probe sources](../../tests/OD.AI.ClaudeProbe/Program.cs).

To evaluate **G-021-002**, run the probe from the project root and consult the [package guide](../../src/OD.AI/Package.md#native-claude).

```powershell
dotnet artifacts/lot-021/claude-probe/OD.AI.ClaudeProbe.dll
```
