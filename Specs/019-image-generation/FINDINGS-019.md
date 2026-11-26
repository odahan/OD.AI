# Findings — LOT-019

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-019-001 — Initial qualification point

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T23:37:44  
Finding: Microsoft.Extensions.AI exposes `IImageGenerator` as an experimental interface. The public signature remains to be qualified. [Microsoft Documentation](https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai).  
Destinations: Local. F-019-002 records the verification on the .NET version of the project.

## F-019-002 — .NET Contract and first qualification target

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T04:16:07  
Finding: The .NET 10 assembly of `Microsoft.Extensions.AI.Abstractions` 10.8.3 exposes `IImageGenerator` with `Experimental("MEAI001")`. `GenerateAsync` accepts a request, options, and a cancellation token, then returns a task producing `ImageGenerationResponse`.  
Evidence: Reflection on the assembly referenced by OD.AI and [Microsoft documentation of `IImageGenerator`](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.iimagegenerator?view=net-10.0-pp).  
Impact: Prioritize an OD.AI facade to avoid imposing the experimental diagnostic on consumers, as for LOT-018. Retain OpenAI Images, model `gpt-image-1.5` and `POST /v1/images/generations`, as the first target. Prepare simulated responses with base64 encoded images, validate sizes and formats for the selected model, then cover invalid response and cancellation. [OpenAI Images Reference](https://developers.openai.com/api/reference/resources/images).  
Destinations: Local. The public OD.AI facade avoids propagating `MEAI001`. F-019-003 updates the target before implementation.

## F-019-003 — Candidate OpenAI target

Status: RESOLVED LOCALLY  
Found at: 2026-11-26T04:22:18  
Finding: OpenAI indicates that the `gpt-image-1.5` model is deprecated. The Images API allows explicitly selecting `gpt-image-2.6-flare` on the same route.  
Evidence: [GPT Image 1.5](https://developers.openai.com/api/docs/models/gpt-image-1.5) · [GPT Image 2.6 Flare](https://developers.openai.com/api/docs/models/gpt-image-2.6-flare) · [Generation Contract](https://developers.openai.com/api/reference/resources/images/methods/generate).  
Impact: `ImageGenerationClient` targets the `gpt-image-2.6-flare` model with the three standard dimensions and PNG, JPEG, and WebP formats. Generation returns an in-memory result with its media type.  
Destinations: Local. The [candidate](CANDIDATE-019.md) and the [package guide](../../src/OD.AI/Package.md#image-generation) describe the contract and its limits.
