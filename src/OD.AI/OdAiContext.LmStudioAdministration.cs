using System.Collections.Concurrent;

namespace OD.AI;

public sealed partial class OdAiContext
{
    private readonly ConcurrentDictionary<Uri, byte> _lmStudioMutations = new();

    /// <summary>Acquires a native LM Studio v1 administrator without contacting the engine.</summary>
    /// <param name="endpoint">The explicit native API base ending in /api/v1/.</param>
    /// <param name="authorize">The host decision for each write. Omit it for read-only access.</param>
    /// <param name="credentialReference">An optional administration credential reference resolved by the host.</param>
    /// <param name="requestTimeout">An optional deadline for each local operation, including follow-up observations.</param>
    /// <param name="cancellationToken">Cancels acquisition.</param>
    public Task<LmStudioModelAdministrator> CreateLmStudioModelAdministratorAsync(Uri endpoint,
        LmStudioMutationAuthorizer? authorize = null, string? credentialReference = null,
        TimeSpan? requestTimeout = null, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireLmStudioAdministration, _ =>
        {
            if (endpoint is null)
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Choose an explicit LM Studio native API base.");

            ResolvedTarget resolved = ResolveProviderTarget(new ChatTarget(ChatProvider.OpenAiCompatible, "lm-studio")
            {
                Endpoint = endpoint,
                Authentication = credentialReference is null ? ChatAuthentication.None : ChatAuthentication.ApiKey,
                CredentialReference = credentialReference,
                RequestTimeout = requestTimeout ?? TimeSpan.FromSeconds(100)
            });
            if (!ProviderCapabilities.For(resolved.Provider).SupportsNativeLmStudio(resolved.Endpoint))
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "The LM Studio administration API base must end in /api/v1/.");

            return Task.FromResult(new LmStudioModelAdministrator(resolved, authorize, _lmStudioMutations,
                _handlerFactory, _credentialResolver, _events));
        }, cancellationToken);
}
