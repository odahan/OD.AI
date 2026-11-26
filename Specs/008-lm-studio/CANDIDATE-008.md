# Local candidate of LOT-008

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

The [local feed](../../artifacts/lot-008/feed) contains `OD.AI` and `OD.AI.Wpf` in version `0.4.0-preview.13`. The OD.AI DLL of the package and that of the native probe have the same [SHA-256 hash](../../artifacts/lot-008/verified-binary.txt). The [Release build](../../artifacts/lot-008/build.txt) succeeds without errors or warnings. The [224 .NET tests](../../artifacts/lot-008/test.txt) and the [nine extended chat probe paths](../../artifacts/lot-008/extended-chat-probe.txt) succeed.

## Qualification matrix

| Path | Status and source |
| --- | --- |
| Chat catalog, explicit selection, complete response, and flow | OD.AI on Bionic 1.2.3+7 with Inkling 2 Mini and on LM Studio 0.4.29+2 with Qwen3.5-35B-A3B. Text responses from both engines may contain `tool_calls: []`. |
| Structured JSON and tools with Bionic | Strict JSON schema and automatic selection observed via direct HTTP with Inkling. The choice imposed by object-form name receives HTTP 400. These observations concern the server and this model. The advanced capabilities of the generic OD.AI client follow their own contract. |
| Native catalog v1 | Bionic and classic LM Studio expose the installed model and the IDs of resident instances. The local catalog does not report downloadable remote models. Downloading uses an external catalog ID or an explicit Hugging Face repository address. |
| Download and progress | LM Studio 0.4.29+2 downloaded All-MiniLM-L6-v2 Q4_K_M via OD.AI. Job `job_d1ddd3ae30` exposes counters up to `20 999 716 / 20 999 716`. The catalog indexed the model after the end notification. The second launch responds `already_downloaded`, without a new job ID. |
| Loading and unloading | Native direct HTTP on Bionic with LFM3 and via OD.AI on classic LM Studio with All-MiniLM-L6-v2. Unloading uses the exact ID. On classic LM Studio, a second administration client observed resident Qwen and the test model present then absent from memory. |
| Context, memory and native parameters | Context of 128 tokens requested and observed for All-MiniLM. Context of 512 tokens, evaluation lot of 64 and KV cache off GPU observed on Bionic with LFM3. Layer distribution and VRAM per instance remain unknown. Windows and NVIDIA readings apply to the entire machine. |
| Access, refusal and concurrency | Anonymous access observed locally. The administration token, pre-write refusals, lack of fallback, local concurrency and wait cancellation were tested by fixtures. A write requires explicit authorization per operation. Local cancellation does not interrupt an engine job. Other consumers can evolve the catalog. |

The [native fixtures](../../tests/OD.AI.Tests/LmStudioAdministrationTests.cs) also cover identity after response, independent reads, job tracking after cancellation and identifier retention in case of read failure. [Native contract v1](https://lmstudio.ai/docs/developer/rest) · [Package guide](../../src/OD.AI/Package.md#lm-studio-model-administration)

## Test on classic LM Studio

On `http://127.0.0.1:1234/api/v1/`, the [probe](../../tests/OD.AI.LmStudioAdministrationProbe/Program.cs) downloads [All-MiniLM-L6-v2 Q4_K_M](https://huggingface.co/second-state/All-MiniLM-L6-v2-Embedding-GGUF), checks Qwen residency and performs the test model loading cycle. The model remains installed after unloading. To replay with the already installed model, specify its key in the last argument.

```powershell
dotnet tests/OD.AI.LmStudioAdministrationProbe/bin/Release/net10.0/OD.AI.LmStudioAdministrationProbe.dll `
  http://127.0.0.1:1234/api/v1/ `
  https://huggingface.co/second-state/All-MiniLM-L6-v2-Embedding-GGUF `
  qwen3.5-35b-a3b Q4_K_M text-embedding-all-minilm-l6-v2-embedding
```

[Download and progress](../../artifacts/lot-008/live-download.txt) · [Loading and unloading](../../artifacts/lot-008/live-residence.txt) · [Memory readings](../../artifacts/lot-008/live-residence-memory.txt) · [Qwen chat after test](../../artifacts/lot-008/live-chat.txt)
