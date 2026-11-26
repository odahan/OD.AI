namespace OD.AI;

/// <summary>Identifies a text embedding model, destination and acquisition defaults.</summary>
/// <param name="Provider">The provider protocol.</param>
/// <param name="Model">The exact model identifier requested on the provider.</param>
public sealed record EmbeddingTarget(ChatProvider Provider, string Model)
{
    /// <summary>Gets the base endpoint. Ollama and the official OpenAI API provide defaults.</summary>
    public Uri? Endpoint { get; init; }

    /// <summary>Gets the transport authentication mode for the selected provider.</summary>
    public ChatAuthentication Authentication { get; init; }

    /// <summary>Gets the opaque API-key reference, when authentication requires it.</summary>
    public string? CredentialReference { get; init; }

    /// <summary>Gets the default requested vector length, or null to use the provider default.</summary>
    public int? Dimensions { get; init; }

    /// <summary>Gets the deadline for each generation, including response reads.</summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(100);
}
