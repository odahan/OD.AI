using System.Collections.Concurrent;

namespace OD.AI;

public sealed partial class OdAiContext
{
    private readonly ConcurrentDictionary<Uri, byte> _ollamaMutations = new();

    /// <summary>Acquires an explicit Ollama administration client without contacting the engine.</summary>
    /// <param name="target">An Ollama destination and a model tag or Hugging Face reference. Chat defaults do not configure administration.</param>
    /// <param name="authorize">The host decision for each write. Omit it to acquire a read-only client.</param>
    /// <param name="cancellationToken">Cancels acquisition.</param>
    public Task<OllamaModelAdministrator> CreateOllamaModelAdministratorAsync(ChatTarget target,
        OllamaMutationAuthorizer? authorize = null, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireOllamaAdministration, _ =>
        {
            ResolvedTarget resolved = ResolveProviderTarget(target);
            if (!ProviderCapabilities.For(resolved.Provider).OllamaAdministration)
                throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, "Choose a native Ollama administration target.");
            return Task.FromResult(new OllamaModelAdministrator(resolved, authorize, _ollamaMutations, _handlerFactory, _events));
        }, cancellationToken);
}
