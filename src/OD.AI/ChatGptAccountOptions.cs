namespace OD.AI;

/// <summary>Registers account access with the application's identity and protected vault.</summary>
/// <param name="ApplicationName">The stable name shown during OpenAI authorization.</param>
/// <param name="Vault">Protected storage belonging to the application and its current user.</param>
public sealed record ChatGptAccountOptions(string ApplicationName, IChatGptAccountVault Vault)
{
    /// <summary>Gets an optional host callback that opens the authorization address in the system browser.</summary>
    public Func<Uri, CancellationToken, Task>? OpenBrowserAsync { get; init; }
}

/// <summary>Stores protected ChatGPT registrations for one application and Windows or platform user.</summary>
public interface IChatGptAccountVault
{
    /// <summary>Acquires exclusive access to a record until the returned lease is disposed.</summary>
    /// <remarks>Coordinate every vault instance and process that shares the same storage. A null reference addresses the application host identity.</remarks>
    ValueTask<IAsyncDisposable> AcquireLeaseAsync(string applicationName, string? reference, CancellationToken cancellationToken);

    /// <summary>Reads a protected record or returns null if it does not exist. A null reference addresses the application host identity.</summary>
    string? Read(string applicationName, string? reference);

    /// <summary>Atomically replaces a protected record. A failed write must retain the previous record. A null reference addresses the host identity.</summary>
    void Write(string applicationName, string? reference, string value);

    /// <summary>Removes the protected record if present. A null reference addresses the host identity.</summary>
    void Remove(string applicationName, string? reference);
}

/// <summary>Describes the locally stored authorization state of one connection.</summary>
public enum ChatGptAccountStatus
{
    /// <summary>Sign in to authorize or renew the local registration.</summary>
    Disconnected,
    /// <summary>The account signed in without granting plan usage.</summary>
    PermissionRequired,
    /// <summary>The account granted plan usage. Inference can still be denied by the provider.</summary>
    Authorized
}
