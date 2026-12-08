using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Identifies the provider used to acquire a chat client.</summary>
public enum ChatProvider
{
    /// <summary>The native Ollama API.</summary>
    Ollama,

    /// <summary>The official OpenAI API using an application-supplied API key.</summary>
    OpenAi,

    /// <summary>An explicitly selected OpenAI-compatible API.</summary>
    OpenAiCompatible,

    /// <summary>The official OpenAI Responses API using an authorized ChatGPT account.</summary>
    ChatGptAccount,

    /// <summary>The official TypeSafe System One API for guided decisions.</summary>
    TypeSafe,

    /// <summary>The official Cohere API for document reranking.</summary>
    Cohere,

    /// <summary>The official ElevenLabs API for transcription and speech synthesis.</summary>
    ElevenLabs,

    /// <summary>The official Anthropic Messages API for Claude.</summary>
    Claude
}

/// <summary>Specifies the transport authentication of a chat target.</summary>
public enum ChatAuthentication
{
    /// <summary>Sends no credential.</summary>
    None,

    /// <summary>Resolves the API-key reference belonging to the target.</summary>
    ApiKey,

    /// <summary>Resolves an opaque reference to an authorized ChatGPT account session.</summary>
    AccountSession
}

/// <summary>Identifies which type of credential the host resolved.</summary>
public enum OdAiCredentialKind
{
    /// <summary>A key intended for API access.</summary>
    ApiKey,

    /// <summary>A user-account session, which cannot be used as an API key.</summary>
    AccountSession
}

/// <summary>A credential retrieved from an application-owned source.</summary>
public sealed class OdAiCredential
{
    /// <summary>Identifies an API key or a user-account session.</summary>
    public OdAiCredential(OdAiCredentialKind kind, string value)
    {
        Kind = kind;
        Value = value;
    }

    /// <summary>Gets the host-declared type of credential.</summary>
    public OdAiCredentialKind Kind { get; }

    /// <summary>Gets the credential for transport authentication.</summary>
    public string Value { get; }
}

/// <summary>Resolves one opaque credential reference for a connection on behalf of the host.</summary>
public delegate ValueTask<OdAiCredential?> OdAiCredentialResolver(string reference, CancellationToken cancellationToken);

/// <summary>Describes a provider destination without requiring a name or persistent profile.</summary>
/// <param name="Provider">The provider protocol.</param>
/// <param name="Model">The exact model identifier understood by the destination.</param>
public sealed record ChatTarget(ChatProvider Provider, string Model)
{
    /// <summary>Gets the endpoint. Official providers and Ollama provide defaults.</summary>
    public Uri? Endpoint { get; init; }

    /// <summary>Gets the authentication mode. OpenAI API, TypeSafe, Cohere, ElevenLabs and Claude require API-key authentication.
    /// ChatGPT account targets require <see cref="ChatAuthentication.AccountSession"/>.</summary>
    public ChatAuthentication Authentication { get; init; }

    /// <summary>Gets the opaque key or account-session reference supplied to the corresponding host resolver.</summary>
    public string? CredentialReference { get; init; }

    /// <summary>Gets the total deadline for each operation, including stream reads.</summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(100);

    /// <summary>Gets defaults to snapshot at acquisition or profile registration.</summary>
    public ChatOptions? Defaults { get; init; }
}

/// <summary>Configures an optional host context.</summary>
public sealed class OdAiOptions
{
    /// <summary>Declares the application open source. The account provider is disabled by default.</summary>
    public bool IsAppOpenSource { get; init; }

    /// <summary>Explicitly registers ChatGPT account access for an eligible application.</summary>
    public ChatGptAccountOptions? ChatGptAccount { get; init; }

    /// <summary>Permits unauthenticated HTTP to explicitly configured private IP literals.</summary>
    public bool AllowPrivateHttp { get; init; }

    /// <summary>Also permits private HTTP host names when private HTTP is enabled. Connections are pinned to private addresses.</summary>
    public bool AllowPrivateHttpHostNames { get; init; }

    /// <summary>Gets a background event sink, or null to disable delivery.</summary>
    public Func<OdAiEvent, CancellationToken, ValueTask>? EventSink { get; init; }

    /// <summary>Gets the maximum number of events waiting for delivery.</summary>
    public int EventCapacity { get; init; } = 128;

    /// <summary>Gets the maximum number of bytes read per provider HTTP response. The default is 64 MiB.</summary>
    public long MaxResponseBytes { get; init; } = ResponseLimitHandler.DefaultMaxBytes;

    /// <summary>Gets the host-owned resolver, called only when a provider operation needs its credential.</summary>
    public OdAiCredentialResolver? CredentialResolver { get; init; }

    /// <summary>Gets the optional store used only by explicit persistent-profile operations.</summary>
    public IChatProfileStore? ProfileStore { get; init; }

    /// <summary>Gets the optional host vault writer used to stage new API keys.</summary>
    public IProfileCredentialWriter? ProfileCredentialWriter { get; init; }
}

