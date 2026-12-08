using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OD.AI;

/// <summary>Runs cancellable requests on the provider route owned by an acquired client.</summary>
internal sealed class ProviderHttpClient : IAsyncDisposable
{
    private static readonly JsonSerializerOptions RequestJson = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly ResolvedTarget _target;
    private readonly OdAiCredentialResolver? _resolver;
    private readonly EventPump? _events;
    private readonly HttpClient _http;
    private readonly string _route;
    private readonly OdAiOperation _operation;
    private readonly OdAiOperation _release;
    private readonly object _lifetime = new();
    private readonly CancellationTokenSource _shutdown = new();
    private Task? _disposal;

    internal ProviderHttpClient(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
        OdAiCredentialResolver? resolver, EventPump? events, string route, OdAiOperation operation, OdAiOperation release)
    {
        if (target.CredentialReference is not null && resolver is null)
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Configure a host API-key resolver for this target.");

        _target = target;
        _resolver = resolver;
        _events = events;
        _route = route;
        _operation = operation;
        _release = release;
        _http = new HttpClient(ProviderFactory.PinPrivateHttp(target, handlerFactory)()) { Timeout = Timeout.InfiniteTimeSpan };
    }

    internal Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken) =>
        RunAsync(_operation, operation, cancellationToken);

    internal Task<T> RunAsync<T>(OdAiOperation kind, Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            var trace = new OperationTrace(_events, kind);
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
                T result = await operation(token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                trace.Report(OdAiStage.Completed);
                return result;
            }
            catch (OperationCanceledException) when (deadline?.IsCancellationRequested == true &&
                !cancellationToken.IsCancellationRequested && !shutdown.IsCancellationRequested)
            {
                var timeout = new OdAiException(OdAiErrorKind.Timeout, "The provider operation exceeded its deadline.");
                trace.ReportFailure(timeout);
                throw timeout;
            }
            catch (Exception error) when (error is JsonException or IOException or HttpRequestException)
            {
                OdAiException classified = error is JsonException
                    ? new(OdAiErrorKind.InvalidResponse, "The provider returned an invalid JSON response.")
                    : new(OdAiErrorKind.Transport, "The provider connection failed.");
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
        }, cancellationToken);

    internal Task<JsonDocument> PostAsync<T>(T payload,
        Func<HttpResponseMessage, CancellationToken, Task<OdAiException>> classifyFailure, CancellationToken token) =>
        SendAsync(CreateJsonContent(payload), ReadJsonAsync, classifyFailure, token);

    internal static JsonContent CreateJsonContent<T>(T payload) => JsonContent.Create(payload, options: RequestJson);

    internal static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response, CancellationToken token)
    {
        await using Stream body = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        return await JsonDocument.ParseAsync(body, cancellationToken: token).ConfigureAwait(false);
    }

    internal Task<T> SendAsync<T>(HttpContent content, Func<HttpResponseMessage, CancellationToken, Task<T>> readResponse,
        Func<HttpResponseMessage, CancellationToken, Task<OdAiException>> classifyFailure, CancellationToken token, string suffix = "") =>
        SendAsync(HttpMethod.Post, _route + suffix, content, readResponse, classifyFailure, token);

    internal async Task<T> SendAsync<T>(HttpMethod method, string path, HttpContent? content,
        Func<HttpResponseMessage, CancellationToken, Task<T>> readResponse,
        Func<HttpResponseMessage, CancellationToken, Task<OdAiException>> classifyFailure, CancellationToken token)
    {
        using var request = new HttpRequestMessage(method, new Uri(_target.Endpoint, path)) { Content = content };
        if (_target.CredentialReference is { } reference)
        {
            string key = await ApiKeyResolution.ResolveAsync(_resolver!, reference, token).ConfigureAwait(false);
            if (_target.Provider == ChatProvider.ElevenLabs)
                request.Headers.Add("xi-api-key", key);
            else
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }

        using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            OdAiException error = await classifyFailure(response, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            throw error;
        }

        return await readResponse(response, token).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        lock (_lifetime)
            return new ValueTask(_disposal ??= Task.Run(async () =>
            {
                var trace = new OperationTrace(_events, _release);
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
            }));
    }
}
