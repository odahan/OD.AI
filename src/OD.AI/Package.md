# OD.AI

OD.AI targets .NET 10 and returns Microsoft.Extensions.AI clients. The package has no dependency on WPF or Microsoft Agent Framework. The package was built with SDK 10.0.204 using C# 14.

Install the package in your application project.

```shell
dotnet add package OD.AI
```

## Acquire a client

```csharp
using Microsoft.Extensions.AI;
using OD.AI;

using IChatClient client = await OdAi.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, model), cancellationToken);
ChatResponse response = await client.GetResponseAsync(text, cancellationToken: cancellationToken);
```

Use an installed model name. The default endpoint is `http://127.0.0.1:11434/`. To use another destination, set `ChatTarget.Endpoint`. HTTPS uses normal certificate validation. The context option `AllowPrivateHttp` enables unauthenticated HTTP to private IP literals. Client acquisition performs no provider request and needs no name or storage.

## Remember a configuration and observe events

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    EventSink = (item, _) =>
    {
        Console.WriteLine($"{item.OperationId} {item.Operation} {item.Stage}");
        return ValueTask.CompletedTask;
    }
}, cancellationToken);

var target = new ChatTarget(ChatProvider.Ollama, model)
{
    RequestTimeout = TimeSpan.FromSeconds(30),
    Defaults = new ChatOptions { Temperature = 0.2f, MaxOutputTokens = 300 }
};

await ai.SetMemoryProfileAsync("summary", target, cancellationToken);
using IChatClient client = await ai.CreateChatClientAsync("summary", cancellationToken);
await foreach (var update in client.GetStreamingResponseAsync(text, cancellationToken: cancellationToken))
{
    Console.Write(update.Text);
}
```

The alias belongs to the context. Updating an alias affects later acquisitions. The owning scope must keep the client alive until the response or stream ends. When deterministic cleanup is required, use `await ((IAsyncDisposable)client).DisposeAsync()` in a `finally` block in place of `using`. For MAF, pass the same client to `ChatClientAgent` and keep it until the run finishes. A context owns its aliases and diagnostics. Each caller owns the client it acquires.

Use `TestConnectionAsync` for HTTP reachability and `DiscoverModelsAsync` to list the installed model identifiers. Neither generates text. Cancellation raises `OperationCanceledException`. Other expected failures are classified by `OdAiException.Kind`. An interrupted stream can already have delivered text. Decide explicitly whether to request generation again.

## Ollama options

The adapter supports text messages with system, user and assistant roles. Supported settings are instructions, temperature, Top P, Top K, output-token limit, stop sequences and Boolean thinking using the additional property `ollama.think`. Request settings take precedence over target defaults. The server supplies defaults for omitted settings. Support for thinking depends on the selected Ollama model. Acquire a new client to use another model.

## Diagnostic behavior

The optional sink executes in the background. Events carry an operation ID, operation, stage, elapsed time and any classified error. They exclude content and destinations. `FirstVisibleText` measures the first nonempty text update. The context bounds its delivery queue. `DroppedEventCount` includes overflows and deliveries that failed or were discarded. Context disposal gives the queue a bounded interval to drain. A blocked sink does not block a provider request.

## Ollama generation metrics

Use `OllamaGenerationMetrics.From(response)` on a complete chat response, or `OllamaGenerationMetrics.From(update)` on the terminal streaming update. The metrics belong to that response and carry the server's total, load, prompt evaluation, and generation durations as `TimeSpan?`, plus input and output token counts. An absent measurement is null and a reported zero is retained. Existing response usage and raw metadata remain available.

## Chat session statistics

Read the snapshot from the acquired client before disposing it. The snapshot covers ended calls on that client and requires no event sink.

```csharp
using IChatClient client = await OdAi.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, model), cancellationToken);
await client.GetResponseAsync(text, cancellationToken: cancellationToken);

ChatSessionSnapshot snapshot = client.GetService<ChatSessionStatistics>()!.GetSnapshot();
Console.WriteLine($"Calls: {snapshot.EndedCalls}, input tokens: {snapshot.InputTokens.ObservedTokens?.ToString() ?? "unknown"}");
Console.WriteLine($"Input token coverage: {snapshot.InputTokens.CallsWithUsage}/{snapshot.EndedCalls}");
```

The snapshot separates completed, failed, cancelled, and abandoned calls. It accumulates elapsed call durations and time to first nonempty text for ended streaming calls. Overlapping calls contribute their full durations, so cumulative duration can exceed elapsed session time. Streams are counted after enumeration starts. A stream that stops before provider completion contributes any usage it supplied before stopping.

Each token metric reports its own coverage. A null count means no ended call provided the metric. Zero is a reported value. OD.AI requests usage in official OpenAI streams. Compatible servers retain their existing request format and counts are collected when supplied. Ollama exposes counts when included in its response, and the ChatGPT account adapter reads usage when present in the completion event.

## OpenAI API and compatible services

Choose the mode at acquisition. Both return the same `IChatClient` and support direct targets and memory aliases.

### Official OpenAI API

Supply an opaque credential reference. The application provides the resolver and owns the actual key. The resolver below uses an environment variable as a local example.

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = (reference, _) =>
    {
        string? key = reference == "openai-api"
            ? Environment.GetEnvironmentVariable("OPENAI_API_KEY")
            : null;

        return ValueTask.FromResult<OdAiCredential?>(key is null
            ? null
            : new OdAiCredential(OdAiCredentialKind.ApiKey, key));
    }
}, cancellationToken);

var target = new ChatTarget(ChatProvider.OpenAi, configuredModel)
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "openai-api"
};

using IChatClient client = await ai.CreateChatClientAsync(target, cancellationToken);
ChatResponse answer = await client.GetResponseAsync(text, cancellationToken: cancellationToken);
```

The official destination is `https://api.openai.com/v1/`. Configure an API key for that destination. The resolver is called when catalogue or chat traffic is requested. A signed-in ChatGPT session does not qualify as an API key.

### OpenAI-compatible service

```csharp
await using var ai = await OdAi.OpenAsync(cancellationToken: cancellationToken);
var target = new ChatTarget(ChatProvider.OpenAiCompatible, configuredModel)
{
    Endpoint = new Uri("http://127.0.0.1:1234/v1/")
};

ModelCatalogue catalogue = await ai.GetModelCatalogueAsync(target, cancellationToken);
using IChatClient client = await ai.CreateChatClientAsync(target, cancellationToken);
await foreach (ChatResponseUpdate update in client.GetStreamingResponseAsync(text, cancellationToken: cancellationToken))
{
    Console.Write(update.Text);
}
```

For an authenticated compatible service, set `Authentication = ChatAuthentication.ApiKey` and a reference belonging to that connection, and supply the corresponding resolver. Use HTTPS for a remote authenticated target. Anonymous private HTTP requires `AllowPrivateHttp` and a private IP literal. Hosts may additionally opt into DNS names with `AllowPrivateHttpHostNames`. The transport checks every resolved address before connecting and connects to a checked IP. The adapter follows no redirects and sends requests only to the selected base and its expected route paths.

### Capabilities and options

| Concern | Official OpenAI API | OpenAI compatible |
| --- | --- | --- |
| Reachability | HEAD on the declared API base. An HTTP response indicates reachability, with no key or catalogue request. | Same behavior on the configured base, including if HEAD receives a method error. |
| Model discovery | `GET models` with the target key. Operational failures are classified. | `GET models`. A 404, 405 or 501 produces `Unsupported`. A valid empty list is `Available` with zero models. You can always provide an explicit model. |
| Text chat | `POST chat/completions`, with a complete response or SSE. | Same relative route. Support depends on the server and model. |
| Generation options | Instructions, temperature, Top P, stop sequences and budget mapped to `max_completion_tokens`. | Same common options, with budget mapped to `max_tokens` for this compatibility contract. |
| Storage option | Set `ChatOptions.AdditionalProperties["openai.store"] = false` to explicitly send `store: false`. Omit it to leave the server's default. | Same wire field when set. Use only on servers that accept it. |
| Beyond text | The [extended chat](#extended-chat) contract identifies the supported model, formats and operations. | Text chat. |

`GetChatCapabilitiesAsync` returns route assessments with provenance. Official contract availability is distinct from support by a particular model. Compatible endpoint support and model-specific controls such as temperature stay unknown until verified. Request values override target defaults per field, including zero and false. Known unsupported request options are rejected before sending. A compatible SSE response must have a finish reason and a `[DONE]` sentinel. Data already received remains available to the caller if the stream later fails. Both access modes use the optional, content-free OD.AI diagnostic hook.

## Sign in with ChatGPT

Use this integration only in a host application that independently satisfies the provider's open-source and registration requirements. OD.AI's noncommercial license does not qualify the bundled samples as an eligible host.

An eligible open-source application declares `IsAppOpenSource = true` and explicitly supplies its stable product name and protected, per-user `IChatGptAccountVault`. Implement `AcquireLeaseAsync` to coordinate all vault instances and processes sharing a record. The library holds the lease across each credential read, renewal and write. Implement atomic writes and keep records isolated by application name and account reference. A null account reference identifies the installation's host identity.

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    IsAppOpenSource = true,
    ChatGptAccount = new ChatGptAccountOptions(applicationName, protectedVault)
}, cancellationToken);

// Run only in response to the user's sign-in command.
ChatGptAccountStatus status = await ai.SignInWithChatGptAsync(accountReference, cancellationToken);
```

Use `GetChatGptAccountStatusAsync` to read local authorization on startup. When it is authorized, obtain `GetModelCatalogueAsync` for a `ChatProvider.ChatGptAccount` target with `ChatAuthentication.AccountSession` and the same `CredentialReference`. Catalogue discovery does not use the target model. Display the returned `DisplayNames` and acquire the client with the selected model identifier. Client acquisition does not open the browser or read the vault. `SignOutOfChatGptAsync` clears the local session and reports whether remote revocation was confirmed.

When a catalogue or inference request rejects the active session with HTTP 401 or 403, OD.AI clears the matching token set under the vault lease and keeps the registration for sign-in. The current call still reports the provider failure. A late rejection leaves a newer access token intact. Explicit plan eligibility and unsupported-route restrictions, usage limits, and temporary service failures preserve the session.

The account route uses the fixed OpenAI Responses endpoint and streams each request with storage disabled. The current adapter supports text and instructions. It checks the selected model against the account catalogue and requires `response.completed` before reporting success. OD.AI never substitutes an API key when the account route fails.

Inference reuses the last successful model catalogue for up to five minutes within the same context, account registration, and access token. Concurrent inference calls share a catalogue lookup when possible. A different token requires a fresh catalogue. `GetModelCatalogueAsync` and `TestConnectionAsync` still contact the provider and refresh the cached list on success.

Chat and account access report `ProviderDisabled` when the host has not enabled the account provider. Speech, decisions, reranking, image generation and embeddings report `Unsupported` for account targets because those adapters are unavailable with this provider. Acquiring one of those clients for an account target reports `CapabilityUnsupported`, including when the target comes from a stored profile.

OD.AI limits each provider HTTP response body to 64 MiB by default. This includes the cumulative SSE stream, JSON, raw audio, and the base64 data inside image response JSON. Set `OdAiOptions.MaxResponseBytes` when opening a context to change the limit. The limit is enforced while reading even when the server omits `Content-Length`. Oversized responses fail with `InvalidResponse`.

The delivery tests qualify the OpenAI and compatibility contracts using synthetic credentials and server responses. They do not certify a specific gateway installation, live OpenAI account or model entitlement.


## Explicit persistent profiles

Choose a host-owned store only when the application needs a durable alias. The direct acquisition and memory alias APIs never open this store.

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    ProfileStore = new JsonChatProfileStore(profileFile)
}, cancellationToken);

ChatProfile created = await ai.SaveProfileAsync("translation", target, cancellationToken: cancellationToken);
using IChatClient client = await ai.CreateChatClientFromStoreAsync("translation", cancellationToken);

ChatProfile current = await ai.LoadProfileAsync("translation", cancellationToken);
await ai.SaveProfileAsync("translation", updatedTarget, current.Revision, cancellationToken);
```

The JSON file uses schema version 1 and case-sensitive aliases. Creation expects an absent alias. Updating requires the last revision read. Writers share a file lock and replace the old file atomically from the same directory. Invalid and unsupported versions are preserved. Saved configuration contains only supported settings and a credential reference. It rejects instructions and endpoint credentials.

Supply an application-owned credential resolver and an optional writer if the application needs to rotate keys. `SaveProfileWithApiKeyAsync` stages a new reference in the vault before committing it to JSON. A failed commit preserves the previous profile and attempts to remove the staged key. The old reference remains available to readers and to rollback after success. Retire it from the vault only after applications using the old snapshot have finished and rollback can no longer require it. After a process interruption, hosts may reconcile orphaned staged references once they know no write using those references remains active.

Native Ollama supports `ollama.num_ctx` as a positive integer and `ollama.think` as a Boolean or one of `"low"`, `"medium"`, and `"high"`, subject to model support.

## Text embeddings

```csharp
using Microsoft.Extensions.AI;
using OD.AI;

var target = new EmbeddingTarget(ChatProvider.Ollama, configuredEmbeddingModel);
using IEmbeddingGenerator<string, Embedding<float>> generator =
    await OdAi.CreateEmbeddingGeneratorAsync(target, cancellationToken);
GeneratedEmbeddings<Embedding<float>> batch =
    await generator.GenerateAsync(texts, cancellationToken: cancellationToken);
```

For official OpenAI, acquire through an `OdAiContext` with a host API-key resolver. Set `Authentication` to `ApiKey` and provide the matching `CredentialReference`. For an OpenAI-compatible endpoint, select `OpenAiCompatible` and supply its explicit base URI. The context's `GetEmbeddingCapabilityAsync` reports route-level support without probing the model. The ChatGPT account route does not provide embeddings.

Acquisition fixes the provider, endpoint, requested model and default dimensions. The generator accepts per-request `EmbeddingGenerationOptions.Dimensions` where the model supports it. The response preserves input order and reports the model returned by the provider when known and the observed vector length. An empty batch returns locally. Blank inputs, malformed batches, duplicate indices and inconsistent vector lengths are rejected. OD.AI sends `truncate: false` to Ollama and rejects official OpenAI batches above 2,048 inputs. Each generation sends one request without automatic retries. The caller owns disposal and may await `IAsyncDisposable.DisposeAsync` for deterministic transport cleanup.

## Guided decisions

```csharp
var target = new ChatTarget(ChatProvider.Ollama, "nimble");
await using DecisionClient client = await OdAi.CreateDecisionClientAsync(target, cancellationToken);

const string ticket = "I was charged twice. Please refund the extra payment.";
ChoiceDecision choice = await client.ChooseAsync(ticket, "Which team should handle this?",
    new Dictionary<string, string> { ["billing"] = "Payments", ["technical"] = "Software" }, cancellationToken);
BinaryDecision refund = await client.AskBinaryAsync(ticket, "Is a refund requested?", cancellationToken);
ScoreDecision urgency = await client.ScoreAsync(ticket, "How urgent is this?",
    ["Routine", "Soon", "Immediate"], cancellationToken);
```

For TypeSafe, acquire through an `OdAiContext` with a host API-key resolver. Select `ChatProvider.TypeSafe`, an available Jev model such as `jev-latest`, `ChatAuthentication.ApiKey`, and the host's credential reference. This target uses the official `https://api.typesafe.ai/` endpoint. For local Ollama, select an explicit System One model such as `nimble` on Ollama 0.35.0 or later. The default destination is loopback without authentication. Both adapters send `POST /v1/systemone` relative to their selected base.

The context accepts a target, a memory alias through `CreateDecisionClientAsync`, or a persistent alias through `CreateDecisionClientFromStoreAsync`. Acquisition does no network I/O. `GetDecisionCapabilityAsync` reports the documented TypeSafe route and reports Ollama model and server support as unknown until established independently. An unsupported route can return `CapabilityUnsupported` at runtime.

Each call submits one text question. Choice uses 2–26 options on Ollama and 1–255 on TypeSafe. Scoring uses 2–10 ordered levels on Ollama and 1–10 on TypeSafe. The score is fractional on a zero-based scale. The binary result gives the probability of true and leaves the decision threshold to the host. Confidence and probabilities follow the provider's contract. The adapter surfaces invalid responses, operational errors and cancellation and makes no fallback requests. The caller owns the client and uses `await using` for cleanup. The adapter was verified against synthetic responses. Live access and installed model versions depend on the deployment.

## Document reranking

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = hostCredentialResolver
}, cancellationToken);

var target = new ChatTarget(ChatProvider.Cohere, "rerank-v5.0-fast")
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "cohere-api"
};

await using RerankClient client = await ai.CreateRerankClientAsync(target, cancellationToken);
IReadOnlyList<RerankedDocument> ranked = await client.RerankAsync(
    "How do I get a duplicate payment refunded?",
    [
        new("invoice", "Information about your invoice."),
        new("password", "Reset your password."),
        new("refund", "Request a refund for a duplicate payment.")
    ],
    limit: 2, cancellationToken: cancellationToken);
```

The client uses Cohere's official `POST https://api.cohere.com/v2/rerank` route. Acquire with an explicit target, a memory alias, or `CreateRerankClientFromStoreAsync` for a persistent alias. Acquisition performs no provider request. The context resolves the host's API key when it sends a request. `GetRerankCapabilityAsync` reports documented route support without checking model access.

Each candidate has a unique, case-sensitive ID. OD.AI sends the texts in input order and maps Cohere's returned indices back to the IDs. The result preserves the returned order and scores. A positive limit caps the results at the number of candidates. Omitting the limit requests every candidate. An empty list returns locally. Invalid inputs or provider indices and scores produce classified errors. The caller can cancel an active request and uses `await using` to release the client.

Cohere recommends at most 1,000 documents per request for performance and can truncate long texts. Score interpretation belongs to the selected model. The adapter was qualified with synthetic Cohere responses. Access to the selected model depends on the host's deployment. [Cohere Rerank v2](https://docs.cohere.com/v2/reference/rerank).

## Speech transcription and synthesis

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = hostCredentialResolver
}, cancellationToken);

var transcriptionTarget = new ChatTarget(ChatProvider.ElevenLabs, "scribe_v3")
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "elevenlabs-api"
};
var synthesisTarget = transcriptionTarget with { Model = "eleven_multilingual_v2" };

await using var transcriber = await ai.CreateSpeechTranscriberAsync(transcriptionTarget, cancellationToken);
await using Stream recording = File.OpenRead(recordingPath);
SpeechTranscript transcript = await transcriber.TranscribeAsync(recording, "fr", cancellationToken);

await using var synthesizer = await ai.CreateSpeechSynthesizerAsync(synthesisTarget, cancellationToken);
SynthesizedSpeech speech = await synthesizer.SynthesizeAsync(textToSpeak, configuredVoiceId, cancellationToken);
await File.WriteAllBytesAsync(outputPath, speech.Audio, cancellationToken);
```

The same acquisition methods accept a memory alias. Use `CreateSpeechTranscriberFromStoreAsync` and `CreateSpeechSynthesizerFromStoreAsync` for persisted aliases. Each client fixes the provider and model at acquisition and resolves its key only when sending. `GetSpeechCapabilityAsync` reports documented routes. Model and voice access depend on the ElevenLabs account.

Transcription accepts a complete RIFF/WAVE recording and reads from the current position, including for a non-seekable stream. The caller owns the stream throughout and disposes it. OD.AI checks the WAV header and leaves audio decoding to the service. The language hint accepts two- or three-letter ISO 639 codes. Passing null lets the provider detect the language. The adapter returns the transcript and any language reported by the provider. [ElevenLabs transcription](https://elevenlabs.io/docs/api-reference/speech-to-text/convert).

Synthesis takes an explicit voice ID available to the host account and returns buffered MP3 bytes in `mp3_44100_128` format. The qualified model determines the language from the text. The result bytes remain usable after the client is disposed. Both clients use the target deadline through response reads, surface cancellation and provider errors, and release their transports through `await using`. The speech adapters were qualified with generated audio and simulated responses. [ElevenLabs synthesis](https://elevenlabs.io/docs/api-reference/text-to-speech/convert).

## Image generation

```csharp
await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = hostCredentialResolver
}, cancellationToken);

var target = new ChatTarget(ChatProvider.OpenAi, "gpt-image-2.6-flare")
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "openai-api",
    RequestTimeout = TimeSpan.FromMinutes(3)
};

await using var generator = await ai.CreateImageGenerationClientAsync(target, cancellationToken);
GeneratedImage image = await generator.GenerateAsync(
    "A lighthouse on a rocky coast at dawn",
    ImageGenerationSize.Landscape,
    ImageOutputFormat.Png,
    cancellationToken);
await File.WriteAllBytesAsync(outputPath, image.Bytes, cancellationToken);
```

The adapter uses `POST https://api.openai.com/v1/images/generations` with the explicitly selected `gpt-image-2.6-flare` model. You can acquire the client using a target, a memory alias, or `CreateImageGenerationClientFromStoreAsync` for a persistent alias. Acquisition does no network I/O. The host resolves the API key when sending. `GetImageGenerationCapabilityAsync` reports the adapter's support for the target. Access to the model depends on the API account. [OpenAI Images API](https://developers.openai.com/api/reference/resources/images/methods/generate).

Each request generates one image. Choose square (1024 × 1024), portrait (1024 × 1536), or landscape (1536 × 1024) and PNG, JPEG, or WebP. The defaults are square and PNG. The client rejects blank prompts, prompts longer than 32,000 UTF-16 code units, and out-of-range option values before sending. The image API uses fixed dimensions and buffered raster results.

The client expects one base64 image. It checks the returned format and size metadata when present and checks the encoded file signature. The host decodes the pixels with its chosen image library. The result exposes the encoded bytes and their media type. The bytes remain usable after client disposal.

Caller cancellation and the target deadline cover the request and response read. Use `await using` to cancel outstanding work and release the transport. Each generation sends one request. The qualification uses synthetic image fixtures and simulated OpenAI responses.

## Extended chat

Use the official OpenAI Chat Completions target with the explicit model `gpt-5.4-mini-2026-03-17` and an API key resolved by the host. The same `IChatClient` acquisition methods work with the target, a memory alias, or a saved profile. Supply the advanced options with each request. `GetChatCapabilitiesAsync` reports structured output, image input, document input, and tool calling for the selected target without probing account access. [Model reference](https://developers.openai.com/api/docs/models/gpt-5.4-mini).

```csharp
using System.Text.Json;
using Microsoft.Extensions.AI;
using OD.AI;

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = hostCredentialResolver
}, cancellationToken);
var target = new ChatTarget(ChatProvider.OpenAi, "gpt-5.4-mini-2026-03-17")
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "openai-api"
};
using IChatClient chat = await ai.CreateChatClientAsync(target, cancellationToken);

using var schema = JsonDocument.Parse("""
    {
      "type": "object",
      "properties": { "summary": { "type": "string" } },
      "required": ["summary"],
      "additionalProperties": false
    }
    """);
ChatMessage[] messages =
[
    new(ChatRole.User,
    [
        new TextContent("Summarize the attached image and report."),
        new DataContent(await File.ReadAllBytesAsync(imagePath, cancellationToken), "image/png"),
        new DataContent(await File.ReadAllBytesAsync(pdfPath, cancellationToken), "application/pdf")
        {
            Name = "report.pdf"
        }
    ])
];
ChatResponse answer = await chat.GetResponseAsync(messages, new ChatOptions
{
    ResponseFormat = ChatResponseFormat.ForJsonSchema(schema.RootElement, "summary")
}, cancellationToken);
```

OD.AI requests strict JSON and validates the complete response locally before returning it. The supported schema subset uses an object root and supports objects with all properties required and `additionalProperties: false`, arrays with an `items` schema, primitive types, primitive enums, nullable types and nested `anyOf`. `title` and `description` are accepted annotations. Other schema keywords, including references and patterns, are rejected before sending. Refusals, truncated output, duplicate JSON property names and out-of-schema results produce `InvalidResponse`. This operation uses `GetResponseAsync`. [Structured Outputs](https://developers.openai.com/api/docs/guides/structured-outputs?api-mode=chat).

Attachments are inline bytes in user messages. The adapter checks the declared media type and file header, with an 8 MB limit per PNG or JPEG and a combined PDF size below 50 MB per request. PDF filenames end in `.pdf`. The endpoint parses the files. Image and PDF inputs can also be used with streamed text output. [Image inputs](https://developers.openai.com/api/docs/guides/images-vision?api-mode=chat) · [PDF inputs](https://developers.openai.com/api/docs/guides/file-inputs).

For a function exchange, pass function declarations in `ChatOptions.Tools` and call `GetResponseAsync` using a separate request from structured output. The response carries `FunctionCallContent` with the ID, name and parsed arguments. The host validates the arguments and decides whether to run the function. To send a result, include the assistant message from the response and a `ChatRole.Tool` message containing `new FunctionResultContent(call.CallId, result)`. A string result is passed as text and other JSON-serializable results are encoded as JSON. OD.AI returns the calls to the host for execution. [Function calling](https://developers.openai.com/api/docs/guides/function-calling).

The existing complete and streamed text chat paths remain available. Qualification uses synthetic attachments, a fixture API key, and simulated provider responses.

## Native Claude

```csharp
using Microsoft.Extensions.AI;
using OD.AI;

await using var ai = await OdAi.OpenAsync(new OdAiOptions
{
    CredentialResolver = hostCredentialResolver
}, cancellationToken);
var target = new ChatTarget(ChatProvider.Claude, "claude-sonnet-5-5")
{
    Authentication = ChatAuthentication.ApiKey,
    CredentialReference = "anthropic-api"
};

ModelCatalogue catalogue = await ai.GetModelCatalogueAsync(target, cancellationToken);
ChatCapabilities capabilities = await ai.GetChatCapabilitiesAsync(target, cancellationToken);
using IChatClient chat = await ai.CreateChatClientAsync(target, cancellationToken);

ChatMessage[] messages = [new(ChatRole.User, "Summarize the requested topic.")];
ChatResponse response = await chat.GetResponseAsync(messages, cancellationToken: cancellationToken);
```

Select the model by its exact ID from the catalogue. OD.AI resolves the API key when it sends the request to `https://api.anthropic.com/`. It sends the explicit `anthropic-version: 2026-10-21` header, reads the paginated catalogue, and uses `/v1/messages` for chat. The same acquisition methods accept a memory alias or an explicitly saved profile. WPF hosts can include `ChatProvider.Claude` in the editor's provider list. [API version](https://platform.claude.com/docs/en/api/versioning) · [Models API](https://platform.claude.com/docs/en/api/models/list).

Complete and streamed text chat use `IChatClient`. Supply an optional positive `MaxOutputTokens` or use the adapter default of 1,024. Instructions and leading text system or developer messages become the Claude system prompt. The stream reports text incrementally and requires Anthropic's `message_stop` event for completion. A missing terminal event, a provider refusal, a deadline and caller cancellation are observable via the normal OD.AI error contracts. [Messages API](https://platform.claude.com/docs/en/api/messages/create) · [Streaming](https://platform.claude.com/docs/en/build-with-claude/streaming).

Anthropic removed `temperature`, `top_p`, and `top_k` from Messages API version `2026-10-21` for every model. Sending any of these parameters returns HTTP 400, including when its value matches the old default. OD.AI rejects the corresponding `Temperature`, `TopP`, and `TopK` options locally. [Anthropic migration guide](https://platform.claude.com/docs/en/api/migration-2026-10-21#sampling-parameters-are-removed).

The qualified models `claude-sonnet-5-5` and `claude-haiku-5-5` accept inline PNG or JPEG images up to 5 MB per image and inline PDF documents in user messages via `DataContent`. The provider's total request limits also apply. Use `ChatResponseFormat.ForJsonSchema` for locally validated structured output with the same schema subset as the OpenAI adapter. The Claude adapter applies the schema and uses the provider's `output_config.format`. [Structured outputs](https://platform.claude.com/docs/en/build-with-claude/structured-outputs) · [PDF support](https://platform.claude.com/docs/en/build-with-claude/pdf-support).

Use complete responses for schema-validated output and function exchanges, in separate requests. For functions, use automatic selection and pass declarations in `ChatOptions.Tools`. The host receives `FunctionCallContent`, validates the arguments and decides whether to execute each call. Send the original assistant message, including any opaque `TextReasoningContent.ProtectedData`, followed by tool messages containing a matching `FunctionResultContent` for each call. Include the tool declarations again for that exchange. Claude uses its signed thinking blocks to resume a tool exchange. OD.AI preserves their opaque data in complete responses. Text streaming returns visible text and terminal usage. [Tool use](https://platform.claude.com/docs/en/agents-and-tools/tool-use/handle-tool-calls) · [Thinking](https://platform.claude.com/docs/en/build-with-claude/thinking).

The candidate uses synthetic fixtures and a simulated Anthropic transport. `GetChatCapabilitiesAsync` reports adapter support for the configured model without checking access in a live API account.

## Ollama model administration

Use a native Ollama target with an explicit `model:tag` or `namespace/model:tag` from the default registry. Inspection, load, and unload also accept `hf.co/owner/repository[:tag]` and `huggingface.co/owner/repository[:tag]`. For residency changes, the engine must already report the selected model as installed and local. Pull remains limited to the default Ollama registry. Client acquisition does no network I/O. Omitting the authorizer gives you a read-only administrator. The operations use Ollama's native API, with the 0.40.18 contract as the fixture baseline. [Versioned Ollama API](https://github.com/ollama/ollama/blob/v0.40.18/docs/api.md).

```csharp
var target = new ChatTarget(ChatProvider.Ollama, "fixture-model:latest")
{
    Endpoint = new Uri("http://127.0.0.1:11434/"),
    RequestTimeout = TimeSpan.FromMinutes(10)
};

await using var admin = await ai.CreateOllamaModelAdministratorAsync(
    target, authorizeModelChange, cancellationToken);
OllamaModelInspection inspection = await admin.InspectAsync(cancellationToken);
OllamaAdministrationCapabilities capabilities = admin.Capabilities;
```

`GetInventoryAsync` reads installed and resident models independently. Each snapshot identifies the route and UTC observation time. A null collection means the route was unavailable. An available collection without the selected tag means the tag was absent at that instant. Installed size comes from `/api/tags`. Runner size, VRAM, active context and expiration come from `/api/ps` when the engine reports them. `InspectAsync` adds model metadata from `/api/show`. A model's advertised context and the context of a loaded runner can differ. [Installed models](https://docs.ollama.com/api/tags) · [Running models](https://docs.ollama.com/api/ps).

The host authorizer receives the operation, destination, exact tag, optional expected digest, load options and the shared-engine isolation assessment before the operation sends any requests. Use the callback to protect models used by your application or managed by someone else. OD.AI detects overlapping changes to the same endpoint within one context. Other contexts and applications can still access the engine. Ollama exposes no exclusive lease or atomic digest check with these operations. [Ollama residency and concurrency](https://docs.ollama.com/faq#how-do-i-keep-a-model-loaded-in-memory-or-make-it-unload-immediately).

- `PullAsync` sends the selected tag to `/api/pull`. The progress observer receives individual layer counters when available. Cancellation or timeout interrupts local waiting. A later inspection can show whether Ollama finished the download.
- `LoadAsync` uses an empty prompt and a complete response on `/api/generate`. `OllamaLoadOptions` supplies a positive `num_ctx` and a positive whole-second `keep_alive`. Omit either option to use engine defaults. Chat-generation options are independent.
- `UnloadAsync` uses `keep_alive: 0`. Inspect the returned observation to see whether the model has left residence. The engine may acknowledge the request while another consumer still has the model in use.

The result pairs an acknowledgement with a new inventory observation. `DesiredStateObserved` is nullable when the adapter lacks the evidence needed to attest the requested effect. Requested digests are compared with reported manifests when available. An incompatible installed/resident digest blocks a change. The digest check establishes an observation of the selected tag and cannot pin a pull to immutable bytes. Load and unload use locally inspectable models. Disposing a chat client or an administrator releases its own resources without sending a residence change. Diagnostic events carry operation and outcome rather than unfiltered engine output.

## LM Studio model administration

Use the OpenAI-compatible endpoint for chat, and acquire a separate administrator from the explicit native v1 endpoint. The native client does not try the chat API, an alternate route, or a default server. Administration is read-only unless the host supplies an authorizer for each write. Supply a separate credential reference if the native endpoint requires a token.

```csharp
await using var ai = await OdAi.OpenAsync(cancellationToken: cancellationToken);
await using var administrator = await ai.CreateLmStudioModelAdministratorAsync(
    new Uri("http://127.0.0.1:1234/api/v1/"),
    cancellationToken: cancellationToken);

LmStudioModelInventory inventory = await administrator.GetInventoryAsync(cancellationToken);
foreach (LmStudioInstalledModel model in inventory.Models)
    Console.WriteLine($"{model.Key}: {model.LoadedInstances.Count} resident instance(s)");
```

- `StartDownloadAsync` accepts a catalogue ID or a Hugging Face HTTPS repository link with an optional quantization. It returns an engine job ID when a download starts. Use `GetDownloadStatusAsync` with that exact ID to read state and progress, then reread the inventory to obtain the installed key. Local cancellation stops waiting. The engine can continue its download and the job can be queried again.
- `LoadAsync` uses an exact installed key. The native API reports an instance ID, and the library rereads the inventory to check the effect. The same catalogue can list several instances of one model. `UnloadAsync` requires an exact resident instance ID and checks its absence after the engine acknowledges the request.
- Load settings are independent of generation settings. Context length, evaluation batch size, and KV-cache placement are optional. Batch size and KV-cache settings depend on the llama.cpp runtime and model type. Read the settings echoed by the load route and those observed in the inventory. The native contract does not provide layer offload or per-instance VRAM bytes through these routes.
- A context rejects concurrent writes to the same native base while a write is in progress. Other contexts, download jobs, the desktop application, and external consumers can still change engine state. If waiting is cancelled during a residence change, reread the inventory before retrying. Disposing the administrator leaves the engine and its models running. [Native v1 API](https://lmstudio.ai/docs/developer/rest)

