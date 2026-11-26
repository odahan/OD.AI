# Findings — LOT-021

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-021-001 — Initial qualification point

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T00:06:45  
Finding: Anthropic documents an OpenAI-compatible layer to try Claude, with behavioral differences for strict tool validation and file inputs. The native API provides a paginated catalog and a typed SSE stream. Verify the API version and capabilities by model at startup.  
Evidence: [OpenAI Compatibility](https://platform.claude.com/docs/en/cli-sdks-libraries/libraries/openai-sdk), [Messages](https://platform.claude.com/docs/en/api/messages), [Models](https://platform.claude.com/docs/en/api/models/list) and [SSE streams](https://platform.claude.com/docs/en/build-with-claude/streaming).  
Destinations: Local. F-021-002 fixes the native API version and the represented models.

## F-021-002 — API Version and selected models

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T04:43:44  
Finding: Anthropic documents version `2026-10-21` for its native API. This version requires the `anthropic-version` header and removes parameters `temperature`, `top_p`, and `top_k` from Messages. The Claude Sonnet 5.5 and Haiku 5.5 identifiers are `claude-sonnet-5-5` and `claude-haiku-5-5`.  
Evidence: [API Versions](https://platform.claude.com/docs/en/api/versioning) · [Claude Models](https://platform.claude.com/docs/en/models/overview) · [Paginated Catalog](https://platform.claude.com/docs/en/api/models/list).  
Impact: Retain `https://api.anthropic.com/`, `anthropic-version: 2026-10-21` and the explicitly selected models Sonnet 5.5 and Haiku 5.5 for the fixtures. Provide the `GET /v1/models` catalog, the full chat, and the SSE stream on `POST /v1/messages`, the JSON schema via `output_config.format`, embedded PNG/JPEG and PDF images, as well as the `tool_use` and `tool_result` exchanges driven by the host. Qualify refusals, cancellations, and incomplete streams. [Message Streams](https://platform.claude.com/docs/en/build-with-claude/streaming) · [Structured Outputs](https://platform.claude.com/docs/en/build-with-claude/structured-outputs) · [PDF Inputs](https://platform.claude.com/docs/en/build-with-claude/pdf-support).  
Destinations: Local. The [package guide](../../src/OD.AI/Package.md#native-claude) describes the connector and capabilities per model.

## F-021-003 — Continuity of function exchanges and limits

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T04:52:50  
Finding: Anthropic enables reasoning by default for Sonnet 5.5 and Haiku 5.5. The return of a tool result resumes the original signed reasoning blocks. Sonnet 5.5 limits explicit tool selection modes in this context.  
Evidence: [Claude Reasoning](https://platform.claude.com/docs/en/build-with-claude/thinking) · [Selection and parallel calls](https://platform.claude.com/docs/en/agents-and-tools/tool-use/parallel-tool-use).  
Impact: The connector retains the signed blocks in `TextReasoningContent.ProtectedData` on complete responses and returns them with the host response. It supports automatic function selection and leaves the execution decision to the host. The stream is used for text responses and ends on `message_stop`.  
Destinations: Local. The [package guide](../../src/OD.AI/Package.md#native-claude) documents the return of calls and signed blocks.
