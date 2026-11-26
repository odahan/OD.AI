# Candidate evidence — LOT-001

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Evaluated Result

- Local package **OD.AI 0.1.0-preview.1**. SHA-256 `B9CF5194D62153669E3C9998F652858DC757C6318E0A707064AEC610FBFBA653`.
- Binary `lib/net10.0/OD.AI.dll`. SHA-256 `C54FAB5940F0FB559197A47A30B28E069E5423E5B04AE2DFB45EF3CD74EE49AA`, identical to the binary loaded by the tests and installed in OllamaCli.
- SDK **10.0.204**, target `net10.0`, **C# 14**, OllamaSharp **5.4.30** and Microsoft.Extensions.AI.Abstractions **10.8.3** for the package. The MAF test consumer references Microsoft.Agents.AI **1.22.0**.
- [Candidate source manifest](../../artifacts/lot-001/source.sha256). Each entry refers to a file relative to the OD.AI root.
- [Test feed package](../../artifacts/lot-001/feed/OD.AI.0.1.0-preview.1.nupkg). [Delivered examples](../../src/OD.AI/Package.md). [CLI consumer source](../../samples/OllamaCli/Program.cs).

## Verifications

| Evidence | Result |
| --- | --- |
| [Release Tests](../../artifacts/lot-001/tests.log) and [TRX results](../../artifacts/lot-001/lot-001.trx) | 22 tests passed, zero failures. Includes read cancellation, STA, concurrency, MAF, redirection deactivation, and hook isolation according to the test paths. |
| [Fabrication](../../artifacts/lot-001/pack.log), [consumer restoration](../../artifacts/lot-001/sample-restore.log) and [compilation](../../artifacts/lot-001/sample-build.log) | Independent consumer installed from a local stream, without project reference to the core and without transitive WPF or MAF. Compilation with zero warnings and zero errors. |
| [Installed package probe](../../artifacts/lot-001/package-smoke.log) | Synthetic loopback server. Complete response, explicitly requested models, refused redirection, two chat requests for two executions and no writing in the working directory. |

Commands `dotnet test` and `dotnet build` included `-m:1`. The evidence uses test transports and a synthetic server. The MAF version of this lot is that of the proof consumer. Validation of specific uses for each driver integration is the responsibility of the concerned lots.

## Ergonomics test G-001-006

Read the two examples in the [documentation included in the package](../../src/OD.AI/Package.md). Verify that the integrator can acquire and own its `IChatClient` in one instruction, recall a configuration by memory alias and plug in their own event collector. The [CLI consumer](../../samples/OllamaCli/Program.cs) provides a starting point for the direct path. Human validation concerns the version and footprint above.


## Translation demonstration with granite4:3b

[GraniteTranslate.exe](../../artifacts/lot-001/feed/GraniteTranslate.exe) is located next to the NuGet. It is a standalone Windows x64 executable, built from the [demonstration CLI](../../samples/GraniteTranslate/Program.cs) with a NuGet reference to OD.AI 0.1.0-preview.1. Its SHA-256 is `769BE94D68F25FE0C308BDC369FD298D90A33B6C4E75EC0D75A7D7B8EA92C078`.

Start Ollama and make the `granite4:3b` model available. From the local stream directory:

```powershell
.\GraniteTranslate.exe
.\GraniteTranslate.exe (Get-Content -Raw -Encoding UTF8 .\source-text.txt)
Get-Content -Raw -Encoding UTF8 .\source-text.txt | .\GraniteTranslate.exe --stdin
```

Without arguments, the CLI translates its embedded paragraph. It uses local port 11434 by default. `--port PORT` selects another loopback port.

The [published CLI probe](../../artifacts/lot-001/translation-smoke.log) verifies the executable against a simulated server. It checks the model, the translation instruction, the inputs and the message in case of missing model. Translation quality with the real model is subject to user testing. The CLI is a complementary consumer of the package identified above.
