# Findings — LOT-020

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-020-001 — Initial qualification point

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T23:37:44  
Finding: The qualification must differentiate structured chat from guided decision and specify the documentary formats actually available.  
Destinations: Local. The candidate exposes structured outputs via `IChatClient` and distinguishes them from the guided decision client. PDF is the qualified document format.

## F-020-002 — First OpenAI qualification scope

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T04:27:18  
Finding: The OD.AI OpenAI transport already uses Chat Completions for text. Its current validation rejects JSON and tool output options. OpenAI documents the strict JSON schema, input images, PDF files, and functions on this route. The `gpt-5.4-mini` model sheet confirms support for images, structured outputs, and functions, and identifies version `gpt-5.4-mini-2026-03-17`.  
Evidence: [Chat Completions API](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create) · [Documentary inputs](https://developers.openai.com/api/docs/guides/file-inputs) · [GPT-5.4 mini](https://developers.openai.com/api/docs/models/gpt-5.4-mini).  
Impact: Retain the official OpenAI API and this model version as the first target. Prepare fixtures for local validation of a response after a request with a strict JSON schema, a PNG or JPEG image, an embedded PDF, and the exchange of a function call with a result provided by the host. Verify the refused formats and the existing text chat.  
Destinations: Local. The [package guide](../../src/OD.AI/Package.md#extended-chat) describes the formats and the target contract.

## F-020-003 — Local validation and chat contract limits

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T04:36:20  
Finding: The transport returns validated complete responses for an explicit subset of JSON Schema. Keywords outside this subset are rejected at input. Function exchanges go through `FunctionCallContent` and `FunctionResultContent`. The host retains the execution decision and validates arguments according to its own policy. JSON outputs and function exchanges use complete responses.  
Evidence: [Schema validation](../../src/OD.AI/OpenAiStructuredSchema.cs) · [Tests](../../tests/OD.AI.Tests/ExtendedChatTests.cs) · [OpenAI Structured Outputs Guide](https://developers.openai.com/api/docs/guides/structured-outputs?api-mode=chat).  
Destinations: Local. Capabilities and their limits are listed in the [package guide](../../src/OD.AI/Package.md#extended-chat).
