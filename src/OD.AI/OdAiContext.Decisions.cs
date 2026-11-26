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
        RunAsync(OdAiOperation.CheckDecisionCapability, _ =>
        {
            ResolvedTarget resolved = ResolveProviderTarget(target);
            return Task.FromResult(resolved.Provider switch
            {
                ChatProvider.TypeSafe => new CapabilityAssessment(CapabilityStatus.Supported,
                    "TypeSafe documents System One on its official route. Model and account access are not probed."),
                ChatProvider.Ollama => new CapabilityAssessment(CapabilityStatus.Unknown,
                    "System One requires a compatible Ollama server and an explicitly selected decision model."),
                _ => new CapabilityAssessment(CapabilityStatus.Unsupported, "The selected provider has no OD.AI decision adapter.")
            });
        }, cancellationToken);

    private DecisionClient AcquireDecision(ResolvedTarget target) => new(target, _handlerFactory, _credentialResolver, _events);
}
