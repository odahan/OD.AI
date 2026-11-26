using System.Text.Json;

namespace OD.AI;

/// <summary>Identifies each separately authorized change to a shared engine.</summary>
public enum OllamaModelOperation
{
    /// <summary>Downloads or updates a model tag.</summary>
    Pull,
    /// <summary>Requests that Ollama bring a model into memory.</summary>
    Load,
    /// <summary>Requests that Ollama expire a resident model.</summary>
    Unload
}

/// <summary>Describes the destination and effect the host is being asked to approve.</summary>
/// <param name="Operation">The requested change.</param>
/// <param name="Endpoint">The fixed engine destination.</param>
/// <param name="Model">The exact requested model tag.</param>
/// <param name="ExpectedDigest">An optional expected manifest SHA-256.</param>
/// <param name="SharedEngineIsolation">Whether the engine can guarantee isolation from other consumers.</param>
/// <param name="LoadOptions">Explicit context and retention options for a load.</param>
public sealed record OllamaMutationRequest(OllamaModelOperation Operation, Uri Endpoint, string Model,
    string? ExpectedDigest, CapabilityAssessment SharedEngineIsolation, OllamaLoadOptions? LoadOptions = null);

/// <summary>Allows the host to approve or deny a specific operation before network access for that operation.</summary>
public delegate ValueTask<bool> OllamaMutationAuthorizer(OllamaMutationRequest request, CancellationToken cancellationToken);

/// <summary>Describes the protocol evidence for each administrative capability.</summary>
/// <param name="Pull">The documented download route.</param>
/// <param name="Load">The documented load operation.</param>
/// <param name="Unload">The documented unload operation.</param>
/// <param name="SharedEngineIsolation">The isolation available from the engine.</param>
public sealed record OllamaAdministrationCapabilities(CapabilityAssessment Pull, CapabilityAssessment Load,
    CapabilityAssessment Unload, CapabilityAssessment SharedEngineIsolation);

/// <summary>Identifies the state of a model in one inventory.</summary>
public enum OllamaModelPresence
{
    /// <summary>The corresponding inventory could not be observed.</summary>
    Unknown,
    /// <summary>The model was absent from an available inventory.</summary>
    Absent,
    /// <summary>The model was present in the observed inventory.</summary>
    Present
}

/// <summary>One reported entry in an Ollama inventory.</summary>
/// <param name="Model">The identifier reported by the engine.</param>
/// <param name="Digest">The manifest digest if reported.</param>
/// <param name="SizeBytes">The bytes reported by this route. The installed route reports storage and the running route reports runner size.</param>
/// <param name="VramBytes">The bytes reported in VRAM by the running route.</param>
/// <param name="ContextLength">The context reported by the running route.</param>
/// <param name="ExpiresAt">The expiration reported by the running route.</param>
public sealed record OllamaInventoryEntry(string Model, string? Digest, long? SizeBytes, long? VramBytes,
    int? ContextLength, DateTimeOffset? ExpiresAt);

/// <summary>A point-in-time observation from one engine route.</summary>
/// <param name="Source">The exact inventory route used.</param>
/// <param name="ObservedAt">The UTC timestamp when the route was observed.</param>
/// <param name="Models">The observed entries. Null means the route was unavailable and an empty list means an observed absence.</param>
public sealed record OllamaInventorySnapshot(Uri Source, DateTimeOffset ObservedAt, IReadOnlyList<OllamaInventoryEntry>? Models);

/// <summary>The independent installed and resident inventories of one engine.</summary>
/// <param name="Installed">The installed inventory.</param>
/// <param name="Resident">The resident inventory.</param>
public sealed record OllamaModelInventory(OllamaInventorySnapshot Installed, OllamaInventorySnapshot Resident);

/// <summary>Identifies the selected model in the separately observed inventories.</summary>
/// <param name="Model">The selected model tag.</param>
/// <param name="Installed">The known installed state.</param>
/// <param name="Resident">The known resident state.</param>
/// <param name="Inventory">The timestamped observations used to determine the states.</param>
public sealed record OllamaModelObservation(string Model, OllamaModelPresence Installed, OllamaModelPresence Resident,
    OllamaModelInventory Inventory);

/// <summary>Available metadata reported by the native show route.</summary>
/// <param name="ModelInfo">Engine metadata, including architecture-specific context metadata when exposed.</param>
/// <param name="Capabilities">Reported model features.</param>
/// <param name="IsRemote">Whether the engine identifies an upstream model.</param>
/// <param name="Source">The native show route.</param>
/// <param name="ObservedAt">The UTC timestamp when metadata was observed.</param>
public sealed record OllamaModelDetails(JsonElement? ModelInfo, IReadOnlyList<string> Capabilities,
    bool IsRemote, Uri Source, DateTimeOffset ObservedAt);

/// <summary>The selected model's inventory observation and inspection metadata.</summary>
/// <param name="Observation">The independently observed states.</param>
/// <param name="Details">The inspection metadata if supplied by the engine.</param>
public sealed record OllamaModelInspection(OllamaModelObservation Observation, OllamaModelDetails? Details);

/// <summary>Options specific to an explicit load.</summary>
/// <param name="ContextLength">Requested positive context length in tokens, or null to use Ollama defaults.</param>
/// <param name="KeepAlive">A positive, whole-second retention request, or null to use Ollama defaults.</param>
public sealed record OllamaLoadOptions(int? ContextLength = null, TimeSpan? KeepAlive = null);

/// <summary>A pull status reported by Ollama.</summary>
/// <param name="Status">The engine status message.</param>
/// <param name="Digest">The layer digest if reported.</param>
/// <param name="TotalBytes">The layer size if reported.</param>
/// <param name="CompletedBytes">The layer bytes completed if reported.</param>
public sealed record OllamaPullProgress(string Status, string? Digest, long? TotalBytes, long? CompletedBytes);

/// <summary>Records the engine acknowledgement and an independent post-operation observation.</summary>
/// <param name="Operation">The acknowledged operation.</param>
/// <param name="Observation">The inspection after acknowledgement.</param>
/// <param name="DesiredStateObserved">Whether the requested effect was observed. Null indicates insufficient evidence.</param>
/// <param name="ObservationError">A stable classification for a failed post-operation observation or identity mismatch.</param>
public sealed record OllamaMutationResult(OllamaModelOperation Operation, OllamaModelObservation Observation,
    bool? DesiredStateObserved, OdAiErrorKind? ObservationError = null);
