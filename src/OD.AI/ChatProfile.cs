namespace OD.AI;

/// <summary>An explicitly persisted target and its optimistic concurrency revision.</summary>
/// <param name="Alias">The case-sensitive persistent alias.</param>
/// <param name="Revision">The revision of this target.</param>
/// <param name="Target">The configuration, with an opaque credential reference when applicable.</param>
public sealed record ChatProfile(string Alias, long Revision, ChatTarget Target);

/// <summary>A host-owned store for explicitly persisted profiles.</summary>
public interface IChatProfileStore
{
    /// <summary>Loads an alias, or returns null when it is absent.</summary>
    Task<ChatProfile?> LoadAsync(string alias, CancellationToken cancellationToken = default);

    /// <summary>Saves a target if the current revision matches. A null revision requires a new alias.</summary>
    /// <remarks>Report stale or occupied revisions with <see cref="OdAiErrorKind.ProfileConflict"/>.
    /// A failed or cancelled save must leave the previous snapshot intact.</remarks>
    Task<ChatProfile> SaveAsync(string alias, ChatTarget target, long? expectedRevision,
        CancellationToken cancellationToken = default);
}

/// <summary>Writes opaque keys into the application's protected credential store.</summary>
public interface IProfileCredentialWriter
{
    /// <summary>Writes a key at a new reference before the profile is committed.</summary>
    Task StoreApiKeyAsync(string reference, string apiKey, CancellationToken cancellationToken);

    /// <summary>Removes an unused staged reference when a profile save has failed.</summary>
    Task RemoveAsync(string reference, CancellationToken cancellationToken);
}

/// <summary>Reports a completed credential rotation and the reference retained for rollback.</summary>
/// <param name="Profile">The newly committed profile snapshot.</param>
/// <param name="PreviousCredentialReference">The prior reference, if one existed.</param>
public sealed record ChatProfileSaveResult(ChatProfile Profile, string? PreviousCredentialReference);

