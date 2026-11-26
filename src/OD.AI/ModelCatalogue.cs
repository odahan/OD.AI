namespace OD.AI;

/// <summary>Describes whether the destination exposes a model catalogue.</summary>
public enum ModelCatalogueStatus
{
    /// <summary>The server returned a list, which may be empty.</summary>
    Available,

    /// <summary>The selected compatible destination did not expose the catalogue route.</summary>
    Unsupported
}

/// <summary>Holds an available model list or an explicit unsupported result.</summary>
/// <param name="Status">The catalogue status.</param>
/// <param name="Models">The returned identifiers. The provider may preserve its catalogue order.</param>
public sealed record ModelCatalogue(ModelCatalogueStatus Status, IReadOnlyList<string> Models)
{
    /// <summary>Gets display labels supplied by the provider, keyed by the exact model identifier.</summary>
    public IReadOnlyDictionary<string, string>? DisplayNames { get; init; }
}

/// <summary>Classifies the evidence available for a capability.</summary>
public enum CapabilityStatus
{
    /// <summary>The provider contract or an observed response establishes the capability.</summary>
    Supported,

    /// <summary>The adapter does not implement this capability, or the endpoint rejected its route.</summary>
    Unsupported,

    /// <summary>Support for the selected endpoint or model has not been established.</summary>
    Unknown
}

/// <summary>Pairs a capability status with the source and scope of the assessment.</summary>
/// <param name="Status">The assessed status.</param>
/// <param name="Provenance">The evidence and its scope.</param>
public sealed record CapabilityAssessment(CapabilityStatus Status, string Provenance);

/// <summary>Describes the selected route without running an inference probe.</summary>
/// <param name="Chat">The documented chat capability of this route.</param>
/// <param name="Streaming">The documented streaming capability of this route.</param>
/// <param name="ModelDiscovery">The documented or observed catalogue capability.</param>
/// <param name="ToolCalling">Tool calling through this adapter.</param>
/// <param name="Temperature">Whether this model accepts a temperature override.</param>
/// <param name="StructuredOutput">Structured output through this adapter.</param>
public sealed record ChatCapabilities(CapabilityAssessment Chat, CapabilityAssessment Streaming,
    CapabilityAssessment ModelDiscovery, CapabilityAssessment ToolCalling, CapabilityAssessment Temperature,
    CapabilityAssessment StructuredOutput)
{
    /// <summary>Gets the image input capability and supported formats for the target.</summary>
    public CapabilityAssessment ImageInput { get; init; } =
        new(CapabilityStatus.Unknown, "Image input support was not supplied.");

    /// <summary>Gets the document input capability and supported formats for the target.</summary>
    public CapabilityAssessment DocumentInput { get; init; } =
        new(CapabilityStatus.Unknown, "Document input support was not supplied.");
}

