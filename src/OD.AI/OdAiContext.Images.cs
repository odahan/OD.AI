namespace OD.AI;

public sealed partial class OdAiContext
{
    /// <summary>Acquires an image generation client for an explicit target without contacting the provider.</summary>
    public Task<ImageGenerationClient> CreateImageGenerationClientAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireImageGenerationClient,
            _ => Task.FromResult(AcquireImageGenerator(ResolveProviderTarget(target))), cancellationToken);

    /// <summary>Acquires an image generation client for a memory alias.</summary>
    public Task<ImageGenerationClient> CreateImageGenerationClientAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireImageGenerationClient,
            _ => Task.FromResult(AcquireImageGenerator(GetMemoryTarget(alias))), cancellationToken);

    /// <summary>Acquires an image generation client for an explicitly persisted alias.</summary>
    public Task<ImageGenerationClient> CreateImageGenerationClientFromStoreAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireImageGenerationClient, async token =>
        {
            ChatProfile profile = await LoadRequiredAsync(alias, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return AcquireImageGenerator(ResolveProviderTarget(profile.Target));
        }, cancellationToken);

    /// <summary>Reports support in the OD.AI image adapter without probing account access.</summary>
    public Task<CapabilityAssessment> GetImageGenerationCapabilityAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.CheckImageGenerationCapability, _ =>
        {
            ResolvedTarget resolved = ResolveProviderTarget(target);
            return Task.FromResult(ProviderCapabilities.For(resolved.Provider).AssessImageGeneration(resolved.Model));
        }, cancellationToken);

    private ImageGenerationClient AcquireImageGenerator(ResolvedTarget target) =>
        new(target, _handlerFactory, _credentialResolver, _events);
}
