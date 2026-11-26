# Local candidate of LOT-019

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified Result

The [local feed](../../artifacts/lot-019/feed) contains the `OD.AI` and `OD.AI.Wpf` packages in version `0.4.0-preview.9`. The 124 fingerprints of the [SHA-256 manifest](../../artifacts/lot-019/manifest-sha256.txt) were verified. The probe's OD.AI library is identical to that of the package.

## Exercised Contract

- **REQ-019-001.** The `ImageGenerationClient` public facade is acquired via explicit target, i.e., memory or persistent profile. The capability verification declares support for the target in OD.AI. The client calls `POST https://api.openai.com/v1/images/generations` with the explicit model `gpt-image-2.6-flare` and an API key resolved by the host at submission. The qualification uses a dummy key. [OpenAI Images](https://developers.openai.com/api/reference/resources/images/methods/generate).
- **REQ-019-002.** The result contains the bytes of an image in memory and its media type. The bytes remain accessible after the client is released. The contract covers sizes 1024 × 1024, 1024 × 1536, and 1536 × 1024 as well as PNG, JPEG, and WebP. The default value is a square PNG. Tests verify invalid options, malformed responses, incompatible encoding and metadata, quota error classification, and cancellation during reading, including during client release. [Package Guide](../../src/OD.AI/Package.md#image-generation).

OpenAI responses are simulated. The [fixtures](../../tests/OD.AI.Tests/ImageFixtures) contain locally generated solid images. Their formats and dimensions were verified with `ffprobe`. Qualification covers the OD.AI path up to the simulated transport. Model access depends on the host's API account.

## Autonomous qualification

The Release compilation succeeded without errors or warnings with the NuGet audit disabled for this run. The 163 tests (159 core including 15 for images, and 4 WPF) and the 10 probe paths succeeded. [Build](../../artifacts/lot-019/build.txt) · [Tests](../../artifacts/lot-019/test.txt) · [Probe](../../artifacts/lot-019/probe.txt) · [Probe Sources](../../tests/OD.AI.ImageProbe/Program.cs).

To evaluate **G-019-002**, run the probe from the root and consult the example and limits in the [package guide](../../src/OD.AI/Package.md#image-generation).

```powershell
dotnet artifacts/lot-019/image-probe/OD.AI.ImageProbe.dll
```
