namespace OD.AI;

public sealed partial class OdAiContext
{
    /// <summary>Acquires an application-owned decision client for an explicit target without contacting the provider.</summary>
    public Task<DecisionClient> CreateDecisionClientAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireDecisionClient, _ => Task.FromResult(AcquireDecision(ResolveProviderTarget(target))), cancellationToken);

    /// <summary>Acquires an application-owned decision client using an existing memory alias.</summary>
    public Task<DecisionClient> CreateDecisionClientAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireDecisionClient, _ => Task.FromResult(AcquireDecision(GetMemoryTarget(alias))), cancellationToken);

    /// <summary>Acquires an application-owned decision client using an explicitly stored alias.</summary>
    public Task<DecisionClient> CreateDecisionClientFromStoreAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireDecisionClient, async token =>
        {
            ChatProfile profile = await LoadRequiredAsync(alias, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return AcquireDecision(ResolveProviderTarget(profile.Target));
        }, cancellationToken);

    /// <summary>Reports the documented decision route capability without probing the selected model.</summary>
    public Task<CapabilityAssessment> GetDecisionCapabilityAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.CheckDecisionCapability, _ => Task.FromResult(
            ProviderCapabilities.For(ResolveProviderTarget(target).Provider).Decision), cancellationToken);

    private DecisionClient AcquireDecision(ResolvedTarget target) => new(target, _handlerFactory, _credentialResolver, _events);
}
