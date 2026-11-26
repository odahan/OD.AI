using System.Net;

namespace OD.AI;

/// <summary>Describes a provider failure without including a response body or endpoint.</summary>
public sealed class OdAiException : Exception
{
    /// <summary>Creates a classified operation error using a message suitable for display and diagnostics.</summary>
    public OdAiException(OdAiErrorKind kind, string message, HttpStatusCode? statusCode = null)
        : base(message)
    {
        Kind = kind;
        StatusCode = statusCode;
    }

    /// <summary>Gets the stable error category.</summary>
    public OdAiErrorKind Kind { get; }

    /// <summary>Gets the HTTP status, if one was received.</summary>
    public HttpStatusCode? StatusCode { get; }
}

/// <summary>Classifies errors independently of provider wording.</summary>
public enum OdAiErrorKind
{
    /// <summary>A target, option, or message cannot be used.</summary>
    InvalidConfiguration,
    /// <summary>The requested memory or persistent profile does not exist.</summary>
    ProfileNotFound,
    /// <summary>A request could not connect, send, or receive.</summary>
    Transport,
    /// <summary>The server denied access.</summary>
    AccessDenied,
    /// <summary>The selected model was not available.</summary>
    ModelNotFound,
    /// <summary>The provider returned an unsuccessful response.</summary>
    ProviderFailure,
    /// <summary>The operation exceeded its configured deadline.</summary>
    Timeout,
    /// <summary>The provider response did not match the expected protocol.</summary>
    InvalidResponse,
    /// <summary>The chat stream stopped before its terminal message.</summary>
    IncompleteResponse,
    /// <summary>The caller or client cancelled the operation.</summary>
    Cancelled,
    /// <summary>The host did not provide a usable API key for the selected target.</summary>
    CredentialUnavailable,
    /// <summary>The provider throttled the request.</summary>
    RateLimited,
    /// <summary>The provider reported exhausted quota.</summary>
    QuotaExceeded,
    /// <summary>The compatible endpoint does not support model discovery.</summary>
    DiscoveryUnsupported,
    /// <summary>The persistent profile revision has changed since it was loaded.</summary>
    ProfileConflict,
    /// <summary>The persistent profile document is unreadable or uses an unsupported schema.</summary>
    InvalidProfileStore,
    /// <summary>No persistent store is configured, or the store could not be accessed.</summary>
    ProfileStoreUnavailable,
    /// <summary>The application has disabled the provider or has not registered it.</summary>
    ProviderDisabled,
    /// <summary>The selected provider or route does not implement the requested capability.</summary>
    CapabilityUnsupported,
    /// <summary>The selected synthesis voice was not found.</summary>
    VoiceNotFound,
    /// <summary>The selected engine or local administration client reported contention.</summary>
    AdministrationBusy,
    /// <summary>The observed model identity could not be reconciled with the requested identity.</summary>
    ModelIdentityMismatch
}

