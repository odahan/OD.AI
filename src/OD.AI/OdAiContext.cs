using System.Text.Json;
using System.ClientModel;
using System.Collections.Concurrent;
using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Owns an application's memory aliases and diagnostic delivery. Acquired clients belong to the caller.</summary>
public sealed partial class OdAiContext : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, ResolvedTarget> _profiles = new(StringComparer.Ordinal);
    private readonly Func<HttpMessageHandler> _handlerFactory;
    private readonly bool _allowPrivateHttp;
    private readonly bool _allowPrivateHttpHostNames;
    private readonly OdAiCredentialResolver? _credentialResolver;
    private readonly ChatGptAccountSession? _chatGptAccount;
    private readonly EventPump? _events;
    private readonly object _lifetime = new();
    private Task? _disposal;

    private OdAiContext(OdAiOptions options, Func<HttpMessageHandler> handlerFactory)
    {
        if (options.MaxResponseBytes <= 0)
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "The provider response size limit must be positive.");
        _handlerFactory = () => new ResponseLimitHandler(handlerFactory(), options.MaxResponseBytes);
        _allowPrivateHttp = options.AllowPrivateHttp;
        _allowPrivateHttpHostNames = options.AllowPrivateHttpHostNames;
        _credentialResolver = options.CredentialResolver;
        if (options.IsAppOpenSource && options.ChatGptAccount is { } account)
            _chatGptAccount = new ChatGptAccountSession(account, _handlerFactory);
        _profileStore = options.ProfileStore;
        _profileCredentialWriter = options.ProfileCredentialWriter;
        if (options.EventSink is { } sink)
        {
            if (options.EventCapacity <= 0)
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "The diagnostic event capacity must be positive.");
            _events = new EventPump(sink, options.EventCapacity);
            _events.Start();
        }
    }

    /// <summary>Gets the number of attempted event deliveries skipped or rejected so far.</summary>
    public long DroppedEventCount => _events?.Dropped ?? 0;

    /// <summary>Gets whether the application may use its explicitly registered ChatGPT account provider.</summary>
    public bool IsChatGptAccountEnabled => _chatGptAccount is not null;

    /// <summary>Reads the locally saved authorization state for an account reference.</summary>
    public Task<ChatGptAccountStatus> GetChatGptAccountStatusAsync(string reference, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.ReadAccountStatus, token => RequireChatGptAccount().StatusAsync(reference, token), cancellationToken);

    /// <summary>Starts explicit authorization in the system browser for an account reference.</summary>
    public Task<ChatGptAccountStatus> SignInWithChatGptAsync(string reference, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.SignIn, token => RequireChatGptAccount().SignInAsync(reference, token), cancellationToken);

    /// <summary>Clears local account credentials and returns whether remote revocation was confirmed.</summary>
    public Task<bool> SignOutOfChatGptAsync(string reference, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.SignOut, token => RequireChatGptAccount().SignOutAsync(reference, token), cancellationToken);

    internal static Task<OdAiContext> OpenAsync(OdAiOptions? options, Func<HttpMessageHandler> handlerFactory,
        CancellationToken cancellationToken = default) =>
        Task.Run(() => new OdAiContext(options ?? new OdAiOptions(), handlerFactory), cancellationToken);

    /// <summary>Replaces an alias with a snapshot of the target. The operation never persists the alias.</summary>
    public Task SetMemoryProfileAsync(string alias, ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.SaveMemoryProfile, _ =>
        {
            ValidateAlias(alias);
            ResolvedTarget resolved = ResolveEnabledTarget(target);
            lock (_lifetime)
            {
                ObjectDisposedException.ThrowIf(_disposal is not null, this);
                _profiles[alias] = resolved;
            }
            return Task.FromResult(true);
        }, cancellationToken);

    /// <summary>Acquires an application-owned client using the supplied target.</summary>
    public Task<IChatClient> CreateChatClientAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync<IChatClient>(OdAiOperation.AcquireClient, _ =>
            Task.FromResult(Acquire(ResolveEnabledTarget(target))), cancellationToken);

    /// <summary>Acquires an application-owned client using an existing memory alias.</summary>
    public Task<IChatClient> CreateChatClientAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync<IChatClient>(OdAiOperation.AcquireClient, _ => Task.FromResult(Acquire(GetMemoryTarget(alias))), cancellationToken);

    /// <summary>Checks the server independently of discovery and model inference.</summary>
    public Task<bool> TestConnectionAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.TestConnection, token => WithTransportAsync(target, (transport, deadline) =>
            transport.TestConnectionAsync(deadline), token), cancellationToken);

    /// <summary>Returns model names or raises a classified error if discovery is unsupported.</summary>
    public async Task<IReadOnlyList<string>> DiscoverModelsAsync(ChatTarget target, CancellationToken cancellationToken = default)
    {
        ModelCatalogue catalogue = await GetModelCatalogueAsync(target, cancellationToken).ConfigureAwait(false);
        if (catalogue.Status == ModelCatalogueStatus.Unsupported)
            throw new OdAiException(OdAiErrorKind.DiscoveryUnsupported, "The compatible endpoint does not expose a model catalogue.");

        return catalogue.Models;
    }

    /// <summary>Distinguishes a successful catalogue, an unsupported route and provider failures.</summary>
    public Task<ModelCatalogue> GetModelCatalogueAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.DiscoverModels, token => WithTransportAsync(target, (transport, deadline) =>
            transport.GetModelCatalogueAsync(deadline), token), cancellationToken);

    /// <summary>Returns the documented route capabilities without sending a provider request.</summary>
    public Task<ChatCapabilities> GetChatCapabilitiesAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            lock (_lifetime)
                ObjectDisposedException.ThrowIf(_disposal is not null, this);
            return ProviderFactory.Describe(ResolveEnabledTarget(target));
        }, cancellationToken);

    /// <summary>Stops accepting work and gives event delivery a bounded drain interval.</summary>
    public ValueTask DisposeAsync()
    {
        lock (_lifetime)
            return new ValueTask(_disposal ??= Task.Run(async () =>
            {
                _profiles.Clear();
                if (_events is not null)
                    await _events.StopAsync().ConfigureAwait(false);
            }));
    }

    /// <summary>Runs even synchronous validation and memory operations off the caller thread.</summary>
    private Task<T> RunAsync<T>(OdAiOperation operation, Func<CancellationToken, Task<T>> action, CancellationToken token) =>
        Task.Run(async () =>
        {
            var trace = new OperationTrace(_events, operation);
            trace.Report(OdAiStage.Started);
            try
            {
                lock (_lifetime)
                    ObjectDisposedException.ThrowIf(_disposal is not null, this);

                token.ThrowIfCancellationRequested();
                T result = await action(token).ConfigureAwait(false);
                trace.Report(OdAiStage.Completed);
                return result;
            }
            catch (Exception error)
            {
                trace.ReportFailure(error);
                throw;
            }
        }, token);

    private async Task<T> WithTransportAsync<T>(ChatTarget target,
        Func<IProviderTransport, CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        ResolvedTarget resolved = ResolveEnabledTarget(target);
        using var transport = ProviderFactory.CreateTransport(resolved, _handlerFactory, _credentialResolver, _chatGptAccount);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(resolved.Timeout);
        try
        {
            T result = await operation(transport, deadline.Token).ConfigureAwait(false);
            deadline.Token.ThrowIfCancellationRequested();
            return result;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && deadline.IsCancellationRequested)
        {
            throw new OdAiException(OdAiErrorKind.Timeout, "The provider operation exceeded its deadline.");
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            throw new OdAiException(OdAiErrorKind.InvalidResponse, "The provider returned an invalid response.");
        }
        catch (Exception error) when (error is IOException or HttpRequestException or ClientResultException)
        {
            throw new OdAiException(OdAiErrorKind.Transport, "The provider connection failed.");
        }
    }

    private ResolvedTarget ResolveEnabledTarget(ChatTarget target)
    {
        if (target?.Provider == ChatProvider.ChatGptAccount && !IsChatGptAccountEnabled)
            _ = RequireChatGptAccount();

        return ResolveProviderTarget(target!);
    }

    private ResolvedTarget ResolveProviderTarget(ChatTarget target) =>
        ResolvedTarget.Create(target, _allowPrivateHttp, _allowPrivateHttpHostNames);

    private IChatClient Acquire(ResolvedTarget target) =>
        ProviderFactory.Acquire(target, _handlerFactory, _credentialResolver, _events, _chatGptAccount);

    private ResolvedTarget GetMemoryTarget(string alias)
    {
        ValidateAlias(alias);
        return _profiles.TryGetValue(alias, out ResolvedTarget? target) ? target :
            throw new OdAiException(OdAiErrorKind.ProfileNotFound, "The in-memory profile does not exist.");
    }

    private ChatGptAccountSession RequireChatGptAccount() => _chatGptAccount ??
        throw new OdAiException(OdAiErrorKind.ProviderDisabled,
            "This application has not enabled Sign in with ChatGPT. Select an available provider.");

    private static void ValidateAlias(string alias)
    {
        if (string.IsNullOrWhiteSpace(alias))
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "A memory alias is required.");
    }
}

