using Microsoft.Extensions.AI;

namespace OD.AI;

public sealed partial class OdAiContext
{
    /// <summary>Acquires an application-owned generator without contacting the provider or resolving credentials.</summary>
    public Task<IEmbeddingGenerator<string, Embedding<float>>> CreateEmbeddingGeneratorAsync(EmbeddingTarget target,
        CancellationToken cancellationToken = default) =>
        RunAsync<IEmbeddingGenerator<string, Embedding<float>>>(OdAiOperation.AcquireEmbeddingGenerator,
            _ => Task.FromResult<IEmbeddingGenerator<string, Embedding<float>>>(ProviderEmbeddingGenerator.Create(
                target, _allowPrivateHttp, _allowPrivateHttpHostNames, _handlerFactory, _credentialResolver, _events)), cancellationToken);

    /// <summary>Reports the embedding route capability independently of chat, without probing a model.</summary>
    public Task<CapabilityAssessment> GetEmbeddingCapabilityAsync(EmbeddingTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.CheckEmbeddingCapability, _ => Task.FromResult(ProviderEmbeddingGenerator.Describe(
            target, _allowPrivateHttp, _allowPrivateHttpHostNames)), cancellationToken);
}
