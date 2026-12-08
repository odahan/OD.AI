using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Creates short-lived OD.AI clients and optional host contexts.</summary>
public static class OdAi
{
    /// <summary>Acquires an application-owned client without a profile store or provider request.</summary>
    public static Task<IChatClient> CreateChatClientAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        Task.Run<IChatClient>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (target?.Provider == ChatProvider.ChatGptAccount)
                throw new OdAiException(OdAiErrorKind.ProviderDisabled,
                    "Sign in with ChatGPT requires an eligible application context and protected session storage.");
            return ProviderFactory.Acquire(ResolvedTarget.Create(target!, allowPrivateHttp: false), ProviderFactory.CreateBoundedHandler, null, null);
        }, cancellationToken);

    /// <summary>Acquires an application-owned generator without a profile store or provider request.</summary>
    public static Task<IEmbeddingGenerator<string, Embedding<float>>> CreateEmbeddingGeneratorAsync(EmbeddingTarget target,
        CancellationToken cancellationToken = default) =>
        Task.Run<IEmbeddingGenerator<string, Embedding<float>>>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ProviderEmbeddingGenerator.Create(target, false, false, ProviderFactory.CreateBoundedHandler, null, null);
        }, cancellationToken);

    /// <summary>Acquires an application-owned decision client for an anonymous target without contacting the provider.</summary>
    public static Task<DecisionClient> CreateDecisionClientAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        Task.Run(() => new DecisionClient(ResolvedTarget.Create(target, allowPrivateHttp: false),
            ProviderFactory.CreateBoundedHandler, null, null), cancellationToken);

    /// <summary>Opens a context for memory aliases and optional events.</summary>
    public static Task<OdAiContext> OpenAsync(OdAiOptions? options = null, CancellationToken cancellationToken = default) =>
        OdAiContext.OpenAsync(options, ProviderFactory.CreateHandler, cancellationToken);
}

