namespace OD.AI;

/// <summary>Defines which OD.AI routes each provider can use and what is known before probing.</summary>
internal sealed class ProviderCapabilities
{
    private const string QualifiedImageModel = "gpt-image-2.6-flare";
    private static readonly CapabilityAssessment UnsupportedImage = new(CapabilityStatus.Unsupported,
        "OD.AI image generation requires the official OpenAI API and gpt-image-2.6-flare.");

    private static readonly IReadOnlyDictionary<ChatProvider, ProviderCapabilities> Matrix =
        new Dictionary<ChatProvider, ProviderCapabilities>
        {
            [ChatProvider.Ollama] = new()
            {
                Chat = new(CapabilityStatus.Supported,
                    "Native Ollama protocol and OD.AI adapter. Model-specific behavior still depends on the server."),
                Embeddings = new(CapabilityStatus.Supported,
                    "Ollama exposes a text embedding route. Model availability depends on the server."),
                Decision = new(CapabilityStatus.Unknown,
                    "System One requires a compatible Ollama server and an explicitly selected decision model."),
                OllamaAdministration = true
            },
            [ChatProvider.OpenAi] = new()
            {
                Chat = new(CapabilityStatus.Supported,
                    "Official OpenAI Chat Completions and Models protocol. Applies to the route, not every model."),
                Embeddings = new(CapabilityStatus.Supported,
                    "OpenAI exposes a text embedding route. Model options depend on the selected model."),
                ImageGeneration = new(CapabilityStatus.Supported,
                    "OD.AI supports OpenAI Images for gpt-image-2.6-flare. Account access is not probed.")
            },
            [ChatProvider.OpenAiCompatible] = new()
            {
                Chat = new(CapabilityStatus.Unknown,
                    "OpenAI-compatible base route configured by the host. No request has established endpoint support."),
                Embeddings = new(CapabilityStatus.Unknown, "The configured endpoint has not been probed for embeddings."),
                LmStudioAdministration = true
            },
            [ChatProvider.ChatGptAccount] = new()
            {
                Chat = new(CapabilityStatus.Supported,
                    "Official ChatGPT account catalogue and Responses streaming. Access depends on account permissions.")
            },
            [ChatProvider.TypeSafe] = new()
            {
                Chat = new(CapabilityStatus.Unsupported, "TypeSafe is available through the decision client."),
                Decision = new(CapabilityStatus.Supported,
                    "TypeSafe documents System One on its official route. Model and account access are not probed.")
            },
            [ChatProvider.Cohere] = new()
            {
                Chat = new(CapabilityStatus.Unsupported, "Cohere is available through the reranking client."),
                Rerank = new(CapabilityStatus.Supported, "Cohere documents Rerank v2. Model and account access are not probed.")
            },
            [ChatProvider.ElevenLabs] = new()
            {
                Chat = new(CapabilityStatus.Unsupported, "ElevenLabs is available through the speech clients."),
                Speech = new(CapabilityStatus.Supported,
                    "ElevenLabs documents transcription and synthesis routes. Model and voice access are not probed.")
            },
            [ChatProvider.Claude] = new()
            {
                Chat = new(CapabilityStatus.Supported, "Official Anthropic Messages and Models routes. Account access is not probed.")
            }
        };

    private ProviderCapabilities() { }

    internal required CapabilityAssessment Chat { get; init; }
    internal CapabilityAssessment Embeddings { get; private init; } =
        new(CapabilityStatus.Unsupported, "The selected provider does not expose text embeddings.");
    internal CapabilityAssessment Decision { get; private init; } =
        new(CapabilityStatus.Unsupported, "The selected provider has no OD.AI decision adapter.");
    internal CapabilityAssessment Rerank { get; private init; } =
        new(CapabilityStatus.Unsupported, "The selected provider has no OD.AI reranking adapter.");
    internal CapabilityAssessment Speech { get; private init; } =
        new(CapabilityStatus.Unsupported, "The selected provider has no OD.AI speech adapter.");
    internal bool OllamaAdministration { get; private init; }
    private CapabilityAssessment ImageGeneration { get; init; } = UnsupportedImage;
    private bool LmStudioAdministration { get; init; }

    internal static ProviderCapabilities For(ChatProvider provider) =>
        Matrix.TryGetValue(provider, out var capabilities)
            ? capabilities
            : throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Select a provider and an explicit model.");

    internal CapabilityAssessment AssessImageGeneration(string model) =>
        model == QualifiedImageModel ? ImageGeneration : UnsupportedImage;

    internal bool SupportsNativeLmStudio(Uri endpoint) =>
        LmStudioAdministration && endpoint.AbsolutePath.EndsWith("/api/v1/", StringComparison.Ordinal);

    internal static void RequireRoute(CapabilityAssessment assessment)
    {
        if (assessment.Status == CapabilityStatus.Unsupported)
            throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, assessment.Provenance);
    }
}
