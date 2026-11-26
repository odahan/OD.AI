using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Generates text embeddings on one explicitly resolved provider route.</summary>
internal sealed class ProviderEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>, IAsyncDisposable
{
    private static readonly JsonSerializerOptions RequestJson = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly ResolvedTarget _target;
    private readonly EmbeddingGeneratorMetadata _metadata;
    private readonly OdAiCredentialResolver? _resolver;
    private readonly EventPump? _events;
    private readonly HttpClient _http;
    private readonly Uri _route;
    private readonly object _lifetime = new();
    private readonly CancellationTokenSource _shutdown = new();
    private Task? _disposal;

    private ProviderEmbeddingGenerator(ResolvedTarget target, int? dimensions, Func<HttpMessageHandler> handlerFactory,
        OdAiCredentialResolver? resolver, EventPump? events)
    {
        _target = target;
        _resolver = resolver;
        _events = events;
        _metadata = new(ProviderFactory.Name(target.Provider), target.Endpoint, target.Model, dimensions);
        _route = new Uri(target.Endpoint, target.Provider == ChatProvider.Ollama ? "api/embed" : "embeddings");
        _http = new HttpClient(ProviderFactory.PinPrivateHttp(target, handlerFactory)()) { Timeout = Timeout.InfiniteTimeSpan };
    }

    internal static ProviderEmbeddingGenerator Create(EmbeddingTarget target, bool allowPrivateHttp, bool allowPrivateHosts,
        Func<HttpMessageHandler> handlerFactory, OdAiCredentialResolver? resolver, EventPump? events)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target.Provider is ChatProvider.ChatGptAccount or ChatProvider.TypeSafe or ChatProvider.Cohere or ChatProvider.ElevenLabs)
            throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, "The selected provider does not support embeddings.");

        ResolvedTarget resolved = Resolve(target, allowPrivateHttp, allowPrivateHosts);
        if (resolved.CredentialReference is not null && resolver is null)
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Configure a host API-key resolver for this target.");

        return new ProviderEmbeddingGenerator(resolved, target.Dimensions, handlerFactory, resolver, events);
    }

    internal static CapabilityAssessment Describe(EmbeddingTarget target, bool allowPrivateHttp, bool allowPrivateHosts)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target.Provider is ChatProvider.ChatGptAccount or ChatProvider.TypeSafe or ChatProvider.Cohere or ChatProvider.ElevenLabs)
            return new(CapabilityStatus.Unsupported, "The selected provider does not expose text embeddings.");

        _ = Resolve(target, allowPrivateHttp, allowPrivateHosts);

        return target.Provider switch
        {
            ChatProvider.Ollama => new(CapabilityStatus.Supported, "Ollama exposes a text embedding route. Model availability depends on the server."),
            ChatProvider.OpenAi => new(CapabilityStatus.Supported, "OpenAI exposes a text embedding route. Model options depend on the selected model."),
            _ => new(CapabilityStatus.Unknown, "The configured endpoint has not been probed for embeddings.")
        };
    }

    /// <inheritdoc />
    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
        Task.Run(() => GenerateCoreAsync(values, options, cancellationToken));

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        if (serviceKey is not null)
            return null;

        return serviceType == typeof(EmbeddingGeneratorMetadata) ? _metadata : serviceType.IsInstanceOfType(this) ? this : null;
    }

    /// <inheritdoc />
    public void Dispose() => _ = StartDisposal();

    /// <inheritdoc />
    public ValueTask DisposeAsync() => new(StartDisposal());

    private Task StartDisposal()
    {
        lock (_lifetime)
            return _disposal ??= Task.Run(async () =>
            {
                var trace = new OperationTrace(_events, OdAiOperation.ReleaseEmbeddingGenerator);
                trace.Report(OdAiStage.Started);
                try
                {
                    try
                    {
                        await _shutdown.CancelAsync().ConfigureAwait(false);
                    }
                    finally
                    {
                        _http.Dispose();
                        _shutdown.Dispose();
                    }
                    trace.Report(OdAiStage.Completed);
                }
                catch (Exception error)
                {
                    trace.ReportFailure(error);
                    throw;
                }
            });
    }

    private async Task<GeneratedEmbeddings<Embedding<float>>> GenerateCoreAsync(IEnumerable<string> values,
        EmbeddingGenerationOptions? options, CancellationToken cancellationToken)
    {
        var trace = new OperationTrace(_events, OdAiOperation.GenerateEmbeddings);
        trace.Report(OdAiStage.Started);
        CancellationTokenSource? deadline = null;
        CancellationToken shutdown = default;
        try
        {
            lock (_lifetime)
            {
                ObjectDisposedException.ThrowIf(_disposal is not null, this);
                shutdown = _shutdown.Token;
                deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, shutdown);
            }

            CancellationToken token = deadline.Token;
            token.ThrowIfCancellationRequested();
            deadline.CancelAfter(_target.Timeout);
            int? dimensions = ResolveDimensions(options);
            List<string> inputs = ReadInputs(values, token);
            var result = inputs.Count == 0
                ? new GeneratedEmbeddings<Embedding<float>>()
                : await SendAsync(inputs, dimensions, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            trace.Report(OdAiStage.Completed);
            return result;
        }
        catch (OperationCanceledException) when (deadline?.IsCancellationRequested == true &&
            !cancellationToken.IsCancellationRequested && !shutdown.IsCancellationRequested)
        {
            var timeout = new OdAiException(OdAiErrorKind.Timeout, "The embedding operation exceeded its deadline.");
            trace.ReportFailure(timeout);
            throw timeout;
        }
        catch (Exception error) when (error is IOException or HttpRequestException or JsonException)
        {
            OdAiException classified = error is JsonException ? EmbeddingResponse.Invalid() :
                new(OdAiErrorKind.Transport, "The embedding provider connection failed.");
            trace.ReportFailure(classified);
            throw classified;
        }
        catch (Exception error)
        {
            trace.ReportFailure(error);
            throw;
        }
        finally
        {
            deadline?.Dispose();
        }
    }

    private async Task<GeneratedEmbeddings<Embedding<float>>> SendAsync(List<string> inputs, int? dimensions, CancellationToken token)
    {
        bool ollama = _target.Provider == ChatProvider.Ollama;
        using var request = new HttpRequestMessage(HttpMethod.Post, _route)
        {
            Content = JsonContent.Create(new RequestBody(_target.Model, inputs, dimensions,
                ollama ? false : null, ollama ? null : "float"), options: RequestJson)
        };
        if (_target.CredentialReference is { } reference)
        {
            string key = await ApiKeyResolution.ResolveAsync(_resolver!, reference, token).ConfigureAwait(false);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }

        using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        await using Stream body = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw await ClassifyFailureAsync(response.StatusCode, body, token).ConfigureAwait(false);

        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: token).ConfigureAwait(false);
        return EmbeddingResponse.Read(document.RootElement, _target, inputs.Count, dimensions, token);
    }

    private async Task<OdAiException> ClassifyFailureAsync(HttpStatusCode status, Stream body, CancellationToken token)
    {
        string? code = null;
        if (_target.Provider != ChatProvider.Ollama && status is HttpStatusCode.BadRequest or HttpStatusCode.NotFound or HttpStatusCode.TooManyRequests)
        {
            try
            {
                using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: token).ConfigureAwait(false);
                code = OpenAiChatResponse.ErrorCode(document.RootElement);
            }
            catch (JsonException)
            {
                // Compatible endpoints may return a non-JSON error body.
            }
        }

        if (_target.Provider == ChatProvider.OpenAiCompatible && (status is HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented ||
            status == HttpStatusCode.NotFound && code is null))
            return new(OdAiErrorKind.CapabilityUnsupported, "The compatible endpoint does not expose the embedding route.", status);

        if (_target.Provider == ChatProvider.Ollama && status == HttpStatusCode.NotFound)
            return new(OdAiErrorKind.ModelNotFound, "The Ollama embedding model was not found.", status);

        return OpenAiChatResponse.Error(code, status);
    }

    private int? ResolveDimensions(EmbeddingGenerationOptions? options)
    {
        if (options?.ModelId is { } model && !string.Equals(model, _target.Model, StringComparison.Ordinal))
            throw Invalid("Acquire a new generator to use a different embedding model.");

        if (options?.RawRepresentationFactory is not null || options?.AdditionalProperties is { Count: > 0 })
            throw Invalid("This embedding generator does not accept provider-specific request overrides.");

        int? dimensions = options?.Dimensions ?? _metadata.DefaultModelDimensions;
        ValidateDimensions(_target.Provider, _target.Model, dimensions);
        return dimensions;
    }

    private static ResolvedTarget Resolve(EmbeddingTarget target, bool allowPrivateHttp, bool allowPrivateHosts)
    {
        ValidateDimensions(target.Provider, target.Model, target.Dimensions);
        return ResolvedTarget.Create(new ChatTarget(target.Provider, target.Model)
        {
            Endpoint = target.Endpoint,
            Authentication = target.Authentication,
            CredentialReference = target.CredentialReference,
            RequestTimeout = target.RequestTimeout
        }, allowPrivateHttp, allowPrivateHosts);
    }

    private static void ValidateDimensions(ChatProvider provider, string model, int? dimensions)
    {
        if (dimensions is <= 0)
            throw Invalid("The requested embedding dimension must be positive.");

        if (dimensions is not null && provider == ChatProvider.OpenAi && model == "text-embedding-ada-002")
            throw Invalid("The selected OpenAI embedding model does not support explicit dimensions.");
    }

    private List<string> ReadInputs(IEnumerable<string> values, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(values);
        var inputs = new List<string>();
        foreach (string value in values)
        {
            token.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(value))
                throw Invalid("Each embedding input must contain text.");
            if (_target.Provider == ChatProvider.OpenAi && inputs.Count == 2048)
                throw Invalid("OpenAI accepts at most 2048 inputs in one embedding batch.");

            inputs.Add(value);
        }
        return inputs;
    }

    private static OdAiException Invalid(string message) => new(OdAiErrorKind.InvalidConfiguration, message);

    private sealed record RequestBody(string Model, List<string> Input, int? Dimensions, bool? Truncate, string? EncodingFormat);
}
