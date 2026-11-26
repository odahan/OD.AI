namespace OD.AI;

public sealed partial class OdAiContext
{
    /// <summary>Acquires a client for an explicit reranking target without contacting the provider.</summary>
    public Task<RerankClient> CreateRerankClientAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireRerankClient, _ => Task.FromResult(AcquireReranker(ResolveProviderTarget(target))), cancellationToken);

    /// <summary>Acquires a reranking client using an existing memory alias.</summary>
    public Task<RerankClient> CreateRerankClientAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireRerankClient, _ => Task.FromResult(AcquireReranker(GetMemoryTarget(alias))), cancellationToken);

    /// <summary>Acquires a reranking client using an explicitly stored alias.</summary>
    public Task<RerankClient> CreateRerankClientFromStoreAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireRerankClient, async token =>
        {
            ChatProfile profile = await LoadRequiredAsync(alias, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return AcquireReranker(ResolveProviderTarget(profile.Target));
        }, cancellationToken);

    /// <summary>Reports documented route support without probing account access or the selected model.</summary>
    public Task<CapabilityAssessment> GetRerankCapabilityAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.CheckRerankCapability, _ => Task.FromResult(ResolveProviderTarget(target).Provider == ChatProvider.Cohere
            ? new CapabilityAssessment(CapabilityStatus.Supported, "Cohere documents Rerank v2. Model and account access are not probed.")
            : new CapabilityAssessment(CapabilityStatus.Unsupported, "The selected provider has no OD.AI reranking adapter.")),
            cancellationToken);

    private RerankClient AcquireReranker(ResolvedTarget target) => new(target, _handlerFactory, _credentialResolver, _events);
}
