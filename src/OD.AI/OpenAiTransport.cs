using System.Net;
using System.Runtime.CompilerServices;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text.Json;
using Microsoft.Extensions.AI;
using OpenAI;

namespace OD.AI;

/// <summary>Uses the SDK's authenticated protocol pipeline while controlling destination and terminal stream parsing.</summary>
internal sealed class OpenAiTransport : IProviderTransport
{
    private readonly ResolvedTarget _target;
    private readonly HttpClient _http;
    private readonly HttpClientPipelineTransport _sdkTransport;
    private readonly OpenAI.Chat.ChatClient _chatClient;
    private readonly OpenAI.Models.OpenAIModelClient _modelClient;

    internal OpenAiTransport(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory, OdAiCredentialResolver? resolver)
    {
        _target = target;
        _http = new HttpClient(new EndpointGuard(target.Endpoint, handlerFactory()))
        {
            Timeout = Timeout.InfiniteTimeSpan
        };
        _sdkTransport = new HttpClientPipelineTransport(_http);
        var options = new OpenAIClientOptions
        {
            Endpoint = target.Endpoint,
            Transport = _sdkTransport,
            NetworkTimeout = target.Timeout,
            RetryPolicy = new ClientRetryPolicy(0),
            EnableDistributedTracing = false,
            ClientLoggingOptions = new ClientLoggingOptions { EnableLogging = false, EnableMessageContentLogging = false }
        };
#pragma warning disable OPENAI001
        var client = new OpenAIClient(new RequestAuthenticationPolicy(resolver, target.CredentialReference), options);
#pragma warning restore OPENAI001
        _chatClient = client.GetChatClient(target.Model);
        _modelClient = client.GetOpenAIModelClient();
    }

    /// <summary>Checks reachability of the declared base without requiring a catalogue or sending credentials.</summary>
    public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Head, _target.Endpoint);
        using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public async Task<ModelCatalogue> GetModelCatalogueAsync(CancellationToken cancellationToken)
    {
        using PipelineResponse response = (await _modelClient.GetModelsAsync(Request(cancellationToken))
            .ConfigureAwait(false)).GetRawResponse();

        if (_target.Provider == ChatProvider.OpenAiCompatible &&
            response.Status is (int)HttpStatusCode.NotFound or (int)HttpStatusCode.MethodNotAllowed or (int)HttpStatusCode.NotImplemented)
            return new ModelCatalogue(ModelCatalogueStatus.Unsupported, []);

        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(Body(response), cancellationToken: cancellationToken).ConfigureAwait(false);
        if (!OpenAiChatResponse.TryProperty(document.RootElement, "data", out var data) || data.ValueKind != JsonValueKind.Array)
            throw OpenAiChatResponse.Invalid();

        var models = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var entry in data.EnumerateArray())
        {
            string? id = OpenAiChatResponse.String(entry, "id");
            if (string.IsNullOrWhiteSpace(id))
                throw OpenAiChatResponse.Invalid();
            models.Add(id);
        }
        return new ModelCatalogue(ModelCatalogueStatus.Available, models.ToArray());
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ProviderUpdate> ReadChatAsync(IEnumerable<ChatMessage> messages, ChatOptions? options,
        bool stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using BinaryContent content = OpenAiRequestOptions.Create(_target, messages, options, stream, cancellationToken,
            out var responseSchema, out var toolNames);
        using PipelineResponse response = (await _chatClient.CompleteChatAsync(content, Request(cancellationToken))
            .ConfigureAwait(false)).GetRawResponse();

        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        var reader = new OpenAiChatResponse(_target.Model, responseSchema, toolNames);
        if (!stream)
        {
            using var document = await JsonDocument.ParseAsync(Body(response), cancellationToken: cancellationToken).ConfigureAwait(false);
            yield return new ProviderUpdate(reader.Read(document.RootElement, streaming: false, cancellationToken), true);
            yield break;
        }

        await foreach (ProviderUpdate update in reader.ReadStreamAsync(Body(response), cancellationToken).ConfigureAwait(false))
            yield return update;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _sdkTransport.Dispose();
        _http.Dispose();
    }

    private static RequestOptions Request(CancellationToken cancellationToken) =>
        new() { BufferResponse = false, CancellationToken = cancellationToken, ErrorOptions = ClientErrorBehaviors.NoThrow };

    private static Stream Body(PipelineResponse response) =>
        response.ContentStream ?? throw OpenAiChatResponse.Invalid();

    private static async Task EnsureSuccessAsync(PipelineResponse response, CancellationToken cancellationToken)
    {
        if (response.Status is >= 200 and < 300)
            return;

        string? code = null;
        if ((response.Status is 404 or 429 or 400) && response.ContentStream is { } body)
        {
            try
            {
                using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken).ConfigureAwait(false);
                code = OpenAiChatResponse.ErrorCode(document.RootElement);
            }
            catch (JsonException)
            {
                // Some compatible gateways return a non-JSON error document.
            }
        }

        throw OpenAiChatResponse.Error(code, (HttpStatusCode)response.Status);
    }

    /// <summary>Resolves each request independently so concurrent sends never share a mutable credential.</summary>
    private sealed class RequestAuthenticationPolicy(OdAiCredentialResolver? resolver, string? reference) : AuthenticationPolicy
    {
        public override void Process(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int currentIndex)
        {
            if (reference is not null)
                throw new NotSupportedException("API-key resolution requires an asynchronous provider request.");

            ProcessNext(message, pipeline, currentIndex);
        }

        public override async ValueTask ProcessAsync(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int currentIndex)
        {
            if (reference is not null)
            {
                string key = await ApiKeyResolution.ResolveAsync(resolver!, reference, message.CancellationToken).ConfigureAwait(false);
                message.Request.Headers.Set("Authorization", "Bearer " + key);
            }

            await ProcessNextAsync(message, pipeline, currentIndex).ConfigureAwait(false);
        }
    }

    /// <summary>Checks the resolved SDK request before the underlying transport can send it.</summary>
    private sealed class EndpointGuard(Uri endpoint, HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        private readonly Uri _chat = new(endpoint, "chat/completions");
        private readonly Uri _models = new(endpoint, "models");

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uri? expected = request.Method == HttpMethod.Post ? _chat :
                request.Method == HttpMethod.Get ? _models :
                request.Method == HttpMethod.Head ? endpoint : null;

            if (expected is null || request.RequestUri is not { IsAbsoluteUri: true } destination ||
                !string.Equals(destination.AbsoluteUri, expected.AbsoluteUri, StringComparison.Ordinal))
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "The request destination differs from the resolved OpenAI route.");

            return base.SendAsync(request, cancellationToken);
        }
    }
}

