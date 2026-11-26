# Local candidate of LOT-006

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified result

The [local flux](../../artifacts/lot-006/feed) contains `OD.AI` and `OD.AI.Wpf` in version `0.4.0-preview.4`. The [SHA-256 manifest](../../artifacts/lot-006/manifest-sha256.txt) identifies the packages and the Windows qualification program. The probe uses the same OD.AI assembly as the flux NuGet.

## Exercised contract

Acquisition provides `IEmbeddingGenerator<string, Embedding<float>>`. The generator captures the provider, destination, model, and default dimension. Requested dimensions can be adjusted by operation when the model allows. The sample records the returned model and actual dimension for two independent targets, respecting cardinality and input order. [Microsoft Abstraction](https://learn.microsoft.com/dotnet/api/microsoft.extensions.ai.iembeddinggenerator-2).

Ollama receives the list of texts and `truncate: false`. OpenAI and compatible responses are reordered according to their indices and the requested encoding is `float`. Support for a compatible destination remains unknown before testing. ChatGPT account routes are unavailable for embeddings. Proofs for this lot use provider doubles and synthetic texts. [Ollama Contract](https://docs.ollama.com/api/embed) · [OpenAI Contract](https://developers.openai.com/api/reference/resources/embeddings/methods/create).

## Autonomous qualification

The [published test program](../../artifacts/lot-006/embedding-probe/OD.AI.EmbeddingProbe.exe) runs with .NET 10 in its publication folder. It exercises six scenarios, including parallel generation on Ollama and OpenAI, lot errors, a compatible path, identifier isolation, and cancellation. [Probe sources](../../tests/OD.AI.EmbeddingProbe/Program.cs) · [Release compilation](../../artifacts/lot-006/build.txt) · [Tests](../../artifacts/lot-006/test.txt) · [Probe result](../../artifacts/lot-006/probe.txt).
