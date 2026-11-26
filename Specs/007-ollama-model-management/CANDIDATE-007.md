# Local candidate for LOT-007

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified result

The [local feed](../../artifacts/lot-007/feed) contains `OD.AI` and `OD.AI.Wpf` in version `0.4.0-preview.12`. The candidate takes the native Ollama contract **0.40.18** as a reference for the fixtures. The distribution lot LOT-009 concerns the historical candidate `0.4.0-preview.11`. [Versioned Ollama API](https://github.com/ollama/ollama/blob/v0.40.18/docs/api.md)

| Requirement | Executed path |
| --- | --- |
| REQ-007-001 | The installed inventory and the resident inventory each have their own route, timestamp, and an available or unknown status. The inspection returns the digest, size, video memory, context, and expiration when Ollama provides them. The fixtures distinguish presence, absence, and unknown status. |
| REQ-007-002 | Downloading, loading, and unloading have explicit authorization per operation. The connector verifies the model, destination, and inventories. The tests control the digest, layer-by-layer progress, cancellation, contention, refusals, and observation after acknowledgment. |
| REQ-007-003 | The probe exercises two chat clients and a profile change, then verifies the absence of administration traffic upon their release. The owner can refuse operations on a protected model. The absence of isolation between consumers is visible before authorization. |
| REQ-007-004 | For a load, the context translates to `num_ctx` and retention to `keep_alive`, in whole seconds. Unloading uses zero. Generation options follow their own contract. Events contain a category and a result without request or response content. |

The limits, including the scope of authorization and the difference between wait stop and engine-side cancellation, are listed in the [package guide](../../src/OD.AI/Package.md#ollama-model-administration).

## Probe on fixtures

The Release compilation succeeded without any warnings or errors. The NuGet audit was disabled during restoration. The 212 tests, including 15 on Ollama administration, and the 14 probe paths succeeded. The 124 footprints were verified and the probe core DLL matches that of the package. [Compilation](../../artifacts/lot-007/build.txt) · [Tests](../../artifacts/lot-007/test.txt) · [Probe](../../artifacts/lot-007/probe.txt) · [SHA-256 Manifest](../../artifacts/lot-007/manifest-sha256.txt)

From the OD.AI root, the following command executes the paths without contacting an engine.

```powershell
dotnet artifacts/lot-007/ollama-admin-probe/OD.AI.OllamaAdministrationProbe.dll
```

## G-007-003 on authorized engine

Human validation requires a destination, a version, and a test model explicitly accepted. Use a dedicated engine and an initially non-resident tag. The path performs a download, a load with a requested context of 4,096 tokens, and then an unload. A distinct OD.AI context observes the residency before and after the operations. Record the progress, the context, and the expiration if returned, as well as the transition observed by the second consumer. The download may add or modify the test tag. The weights remain installed after unloading.

```powershell
dotnet artifacts/lot-007/ollama-admin-probe/OD.AI.OllamaAdministrationProbe.dll --live '<dedicated engine URI>' '<model:tag>' '<reported version>' --allow-engine-changes
```

On November 26, 2026, at 08:11 (Paris time), the `0.4.0-preview.12` candidate probe succeeded on Ollama `0.40.18` at `http://127.0.0.1:11434/` with `gemma4:12b`, already installed and initially non-resident. Ollama reused the existing layers, verified their integrity, and confirmed the success of the download. The explicit load was observed with a context of 4,096 tokens and a retention of two minutes. After the explicit unload, the second OD.AI context confirmed that the tag remained installed and that the model was no longer resident. Olivier validated the test. [Test Log](../../artifacts/lot-007-live/gemma4-12b.txt) · [G-007-003](GATES-007.md#g-007-003--ollama-operations-on-an-authorized-engine) · [Probe Sources](../../tests/OD.AI.OllamaAdministrationProbe/LiveProbe.cs)

Log SHA-256 `A2481E50D8AEBC0CC1299A710A03C228F05E103D7F33474D9D6F71D6883577CB`.
