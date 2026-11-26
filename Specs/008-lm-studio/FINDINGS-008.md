# Findings — LOT-008

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-008-001 — Two distinct surfaces

Status: RESOLVED LOCALLY  
Found at: 2026-11-24T23:46:22  
Finding: The matrix and EC-07 distinguish the compatible API from the native API. The effective exposure of offload and cache settings must be measured in each retained surface.  
Evidence: EC-07 and LM Studio lines in the feature matrix. See the context of [SPEC-008](SPEC-008.md).  
Destinations: Local. See the [capability matrix](CANDIDATE-008.md#qualification-matrix).

## F-008-002 — Reference engine unavailable locally

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T20:57:53  
Finding: The lms CLI is installed and reports that the server is stopped. The lms ls and lms ps commands detect neither an active application nor a valid installation. The CLI version does not provide the engine version.  
Evidence: lms version, lms server status, lms ls and lms ps. The [official documentation](https://lmstudio.ai/docs/developer/rest) describes the native v1 contract starting from LM Studio 0.4.0.  
Impact: The G-008-001 fixtures can be prepared. G-008-002 awaits an authorized test instance and model.  
Destinations: Local. Finding F-008-003 identifies the engine and port accessible outside the sandbox.

## F-008-003 — Initial qualification on Bionic 1.2.3+7

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T21:06:43  
Finding: The reference server responds on http://127.0.0.1:1235 outside the sandbox. The compatible catalog and the native v1 catalog return HTTP 200. The direct HTTP test of the compatible chat with thinkingmachines/inkling-2-mini returns PONG in complete response and in finished SSE stream with reasoning_effort set to low. The OD.AI 0.4.0-preview.12 client finds the model in the catalog. Its chat request, without reasoning_effort setting, is canceled by the probe after 50 seconds before receiving the complete response. The cause remains to be isolated.  
Evidence: GET /v1/models, GET /api/v1/models and POST /v1/chat/completions. The native catalog identifies a llama.cpp instance, an active context of 16,384 tokens, and offload_kv_cache_to_gpu set to true.  
Impact: The OD.AI discovery and direct HTTP chat are proven on this instance. Validation of the chat via OD.AI remains to be done. Download, loading, unloading operations, and human validation remain to be qualified.  
Destinations: Local. See the [candidate qualification](CANDIDATE-008.md).

## F-008-004 — Complete response rejected by OD.AI

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T21:14:20  
Finding: On Bionic 1.2.3+7 at rest, OD.AI 0.4.0-preview.12 finds Inkling 2 Mini and receives PONG in streaming in 3.2 s. In a full response, the server returns tool_calls: [] with finish_reason: stop. The reader considers the present field as a call and rejects the response.  
Evidence: The direct HTTP POST finishes in 2.8 s with default reasoning and 3.4 s in low. The direct HTTP SSE gives PONG in 2.9 s and a DONE marker. The full response reader rejects the combination of an empty array and normal stop in OpenAiChatResponse.Read.  
Impact: The initial 50 s delay does not recur. Its cause remains undetermined. Compatible full chat requires a reader fix and a regression fixture.  
Evidence memory: The Q4_K_M GGUF is declared at 18,119,935,914 bytes. The RTX 4080 reports 16,376 MiB total and 153 to 157 MiB free in the readings. The llama.cpp engine reports an active context of 16,384 tokens and the KV cache on GPU. The distribution of layers between RAM and VRAM remains undetermined.  
Destinations: Local. The reader accepts the empty array with a normal stop and rejects malformed fields as well as tool_calls ends without a call. The 215 .NET tests pass. The corrected local binary OD.AI 0.4.0-preview.12 (SHA-256 7A714E08E7ADF694187E7016D3C97ABD9311E8BC902E5E36EB08F6E1F4BD47E9) receives PONG in 3.3 s in full response and in 2.9 s in streaming on Bionic 1.2.3+7.

## F-008-005 — Capabilities and refusals observed on Bionic

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T21:21:04  
Finding: On Bionic 1.2.3+7 with Inkling 2 Mini, the direct HTTP chat accepts a strict JSON schema and a dummy tool with tool_choice=auto. The name-imposed choice in object form is rejected with HTTP 400. No tool executed.  
Evidence: The native v1 catalog reports an exact instance and its active configuration. A dummy download job and a dummy unload identifier return HTTP 404. The instance catalog is identical before and after. Advanced chat calls evaluate the server in direct HTTP.  
Impact: Capabilities distinguish selection modes. Positive native paths for download, progression, loading, and unloading remain to be qualified.  
Destinations: Local. See the [qualified contract](CANDIDATE-008.md#qualification-matrix).

## F-008-006 — Loading and unloading of LFM3 on Bionic

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T21:29:35  
Finding: On Bionic 1.2.3+7, direct HTTP load and unload calls return HTTP 200 for LFM3 Omni 2B. The native catalog confirms the transition installed without instance → instance lfm3-omni-2b → installed without instance. Inkling 2 Mini appears in the catalog under the same identifier before, during, and after.  
Evidence: The server reports 7.077 s of loading with llama.cpp, a context of 512 tokens, a batch of 64, and the KV cache off GPU. The unload targets exactly instance_id=lfm3-omni-2b.  
Impact: Windows readings before, during, and after indicate 3,636, 971, and 2,310 MiB of free RAM. NVIDIA reports 202, 202, and 1,922 MiB of free VRAM on the RTX 4080. These global values do not measure the distribution of layers per instance. Download and its progression, evidence via OD.AI, and human validation remain.  
Destinations: Local. See the [residency operations comparison](CANDIDATE-008.md#qualification-matrix).

## F-008-007 — Compatible chat on classic LM Studio

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T21:59:40  
Finding: LM Studio 0.4.29+2 exposes native and compatible catalogs on http://127.0.0.1:1234.. The qwen3.5-35b-a3b model is already loaded under llama.cpp with a context of 8,192 tokens.  
Evidence: The same local binary OD.AI 0.4.0-preview.12 corrected, SHA-256 7A714E08E7ADF694187E7016D3C97ABD9311E8BC902E5E36EB08F6E1F4BD47E9, discovers Qwen and receives PONG in 3.3 s in full response and 2.6 s in streaming. Direct HTTP calls return HTTP 200. The full response contains tool_calls: [] and finish_reason: stop, like Bionic. The SSE stream ends with stop then DONE.  
Destinations: Local. The correction of F-008-004 is confirmed on classic LM Studio. The test covers text and catalogs with the model already loaded.

## F-008-008 — Test model download and indexing

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T22:13:46  
Finding: LM Studio 0.4.29+2 refuses a Hugging Face URL targeting the GGUF file. The repository with an explicit quantization starts job job_d1ddd3ae30. The model appears in the catalog after the completed status.  
Evidence: [Download progress](../../artifacts/lot-008/live-download.txt) and [residency cycle](../../artifacts/lot-008/live-residence.txt). On the second attempt, the server confirms already_downloaded without a new job.  
Destinations: Local. The client validates repository URLs. The probe waits for the catalog after the download ends, then verifies residency with a second client.
