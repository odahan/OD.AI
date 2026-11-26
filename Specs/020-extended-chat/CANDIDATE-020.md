# Local candidate of LOT-020

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified Result

The [local feed](../../artifacts/lot-020/feed) contains `OD.AI` and `OD.AI.Wpf` in version `0.4.0-preview.10`. The 124 footprints of the [SHA-256 manifest](../../artifacts/lot-020/manifest-sha256.txt) have been verified. The OD.AI DLL of the probe is identical to that of the package.

## Exercised Contract

The qualified target uses the official `POST https://api.openai.com/v1/chat/completions` API, the `gpt-5.4-mini-2026-03-17` model, and an API key resolved by the host. Tests use a dummy key, synthetic images, a one-page PDF built for testing, and simulated responses. Access to the model depends on the API account. [Chat Completions API](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create).

| Requirement | Qualified Path |
| --- | --- |
| REQ-020-001 | The client transmits a strict JSON schema and validates the complete response locally. Tests cover compliant, out-of-schema, duplicated, incomplete, or rejected data. PNG, JPEG, and PDF inputs are transmitted as embedded attachments. Unsupported schema formats and keywords produce an explicit error. |
| REQ-020-002 | The client transmits function definitions, returns the ID, name, and arguments in `FunctionCallContent`, and transmits a result provided by the host in `FunctionResultContent`. The host maintains execution control. Capabilities are viewable by target. The probe also verifies full and streaming text chat on official and compatible OpenAI routes. |

The [package guide](../../src/OD.AI/Package.md#extended-chat) describes the JSON Schema subset and format limitations. Schema outputs and function exchanges are used via `GetResponseAsync` during distinct requests.

## Autonomous qualification

The Release compilation succeeded without errors or warnings with the NuGet audit disabled for this execution. The 182 tests (178 core, including 19 for advanced chat, and 4 WPF) and the eight probe paths succeeded. [Compilation](../../artifacts/lot-020/build.txt) · [Tests](../../artifacts/lot-020/test.txt) · [Probe](../../artifacts/lot-020/probe.txt) · [Probe Sources](../../tests/OD.AI.ExtendedChatProbe/Program.cs).

To evaluate **G-020-002**, run the probe from the project root and consult the [package guide](../../src/OD.AI/Package.md#extended-chat).

```powershell
dotnet artifacts/lot-020/extended-chat-probe/OD.AI.ExtendedChatProbe.dll
```
