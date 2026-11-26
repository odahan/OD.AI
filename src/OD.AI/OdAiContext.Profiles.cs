using Microsoft.Extensions.AI;

namespace OD.AI;

public sealed partial class OdAiContext
{
    private readonly IChatProfileStore? _profileStore;
    private readonly IProfileCredentialWriter? _profileCredentialWriter;

    /// <summary>Checks a target using the same validation as client acquisition, without contacting the provider.</summary>
    public Task ValidateTargetAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.ValidateTarget, _ => Task.FromResult(ResolveEnabledTarget(target)), cancellationToken);

    /// <summary>Loads an explicitly stored profile without consulting memory aliases or contacting the provider.</summary>
    public Task<ChatProfile> LoadProfileAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.LoadPersistentProfile, token => LoadRequiredAsync(alias, token), cancellationToken);

    /// <summary>Saves a profile without resolving credentials or contacting the provider.</summary>
    /// <param name="alias">The persistent alias.</param>
    /// <param name="target">The target to store.</param>
    /// <param name="expectedRevision">The last loaded revision, or null to create an alias.</param>
    /// <param name="cancellationToken">The token to cancel work before the commit.</param>
    public Task<ChatProfile> SaveProfileAsync(string alias, ChatTarget target, long? expectedRevision = null,
        CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.SavePersistentProfile, token =>
            SaveValidatedAsync(RequireStore(), alias, target, expectedRevision, token), cancellationToken);

    /// <summary>Acquires an application-owned client using an explicitly stored alias.</summary>
    public Task<IChatClient> CreateChatClientFromStoreAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync<IChatClient>(OdAiOperation.AcquireClient, async token =>
        {
            ChatProfile profile = await LoadRequiredAsync(alias, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return Acquire(ResolveEnabledTarget(profile.Target));
        }, cancellationToken);

    /// <summary>Stages a new key in the host vault before committing its reference to the profile.</summary>
    /// <remarks>The previous reference is retained for existing readers and rollback. The host may retire it when safe.</remarks>
    public Task<ChatProfileSaveResult> SaveProfileWithApiKeyAsync(string alias, ChatTarget target, string apiKey,
        long? expectedRevision = null, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.SavePersistentProfile, async token =>
        {
            IChatProfileStore store = RequireStore();
            IProfileCredentialWriter writer = _profileCredentialWriter ??
                throw new OdAiException(OdAiErrorKind.CredentialUnavailable, "No profile credential writer is configured.");
            if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Any(char.IsControl))
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "A usable API key is required.");

            ChatProfile? previous = await ReadProfileAsync(store, alias, token).ConfigureAwait(false);
            if (previous?.Revision != expectedRevision)
                throw new OdAiException(OdAiErrorKind.ProfileConflict, "The persistent profile has changed. Reload it before saving.");

            string reference = $"odai-profile-{Guid.NewGuid():N}";
            ChatTarget updated = target with { Authentication = ChatAuthentication.ApiKey, CredentialReference = reference };
            _ = ResolveEnabledTarget(updated);
            try
            {
                await writer.StoreApiKeyAsync(reference, apiKey, token).ConfigureAwait(false);
            }
            catch (Exception error)
            {
                await TryRemoveStagedKeyAsync(writer, reference).ConfigureAwait(false);
                if (error is OperationCanceledException && token.IsCancellationRequested)
                    token.ThrowIfCancellationRequested();

                throw new OdAiException(OdAiErrorKind.CredentialUnavailable, "The protected credential could not be saved.");
            }

            ChatProfile saved;
            try
            {
                saved = await SaveValidatedAsync(store, alias, updated, expectedRevision, token).ConfigureAwait(false);
            }
            catch
            {
                await TryRemoveStagedKeyAsync(writer, reference).ConfigureAwait(false);
                throw;
            }
            return new ChatProfileSaveResult(saved, previous?.Target.CredentialReference);
        }, cancellationToken);

    private async Task<ChatProfile> LoadRequiredAsync(string alias, CancellationToken token)
    {
        IChatProfileStore store = RequireStore();
        ChatProfile profile = await ReadProfileAsync(store, alias, token).ConfigureAwait(false) ??
            throw new OdAiException(OdAiErrorKind.ProfileNotFound, "The persistent chat profile does not exist.");
        _ = ResolvedTarget.Create(profile.Target, _allowPrivateHttp, _allowPrivateHttpHostNames);
        return profile;
    }

    private static async Task<ChatProfile?> ReadProfileAsync(IChatProfileStore store, string alias, CancellationToken token)
    {
        ChatProfile? profile = await AccessStoreAsync(() => store.LoadAsync(alias, token)).ConfigureAwait(false);
        if (profile is not null && (profile.Revision < 1 || !string.Equals(profile.Alias, alias, StringComparison.Ordinal)))
            throw new OdAiException(OdAiErrorKind.InvalidProfileStore, "The persistent profile store returned an inconsistent profile.");

        return profile;
    }

    private Task<ChatProfile> SaveValidatedAsync(IChatProfileStore store, string alias, ChatTarget target,
        long? expectedRevision, CancellationToken token)
    {
        ResolvedTarget resolved = ResolveEnabledTarget(target);
        return AccessStoreAsync(() => store.SaveAsync(alias, target with { Defaults = resolved.Defaults }, expectedRevision, token));
    }

    private IChatProfileStore RequireStore() => _profileStore ??
        throw new OdAiException(OdAiErrorKind.ProfileStoreUnavailable, "No persistent chat profile store is configured.");

    private static async Task<T> AccessStoreAsync<T>(Func<Task<T>> access)
    {
        try
        {
            return await access().ConfigureAwait(false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new OdAiException(OdAiErrorKind.ProfileStoreUnavailable, "The persistent chat profile store could not be accessed.");
        }
    }

    private static async Task TryRemoveStagedKeyAsync(IProfileCredentialWriter writer, string reference)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try
        {
            await writer.RemoveAsync(reference, deadline.Token).WaitAsync(deadline.Token).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // The previously committed key remains available even if cleanup of the new reference fails.
        }
    }
}

