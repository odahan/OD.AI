namespace OD.AI;

/// <summary>Identifies a native LM Studio operation that changes the engine or its library.</summary>
public enum LmStudioModelOperation
{
    /// <summary>Starts a model download.</summary>
    Download,
    /// <summary>Loads an installed model.</summary>
    Load,
    /// <summary>Unloads an exact instance.</summary>
    Unload
}

/// <summary>Describes the exact native operation for the host to authorize.</summary>
/// <param name="Operation">The requested operation.</param>
/// <param name="Endpoint">The fixed native v1 API base.</param>
/// <param name="Identifier">The download source, installed model key, or instance ID, according to the operation.</param>
/// <param name="LoadOptions">Explicit loading settings, when supplied.</param>
/// <param name="Quantization">Explicit download quantization, when supplied.</param>
public sealed record LmStudioMutationRequest(LmStudioModelOperation Operation, Uri Endpoint, string Identifier,
    LmStudioLoadOptions? LoadOptions = null, string? Quantization = null);

/// <summary>Allows the host to approve a specific write on a shared engine before network access for that write.</summary>
public delegate ValueTask<bool> LmStudioMutationAuthorizer(LmStudioMutationRequest request, CancellationToken cancellationToken);

/// <summary>Native v1 load settings. Null values leave engine defaults in effect.</summary>
/// <param name="ContextLength">Requested context length in tokens.</param>
/// <param name="EvalBatchSize">Requested evaluation batch size for a compatible llama.cpp model.</param>
/// <param name="OffloadKvCacheToGpu">Requested KV-cache placement for a compatible llama.cpp model.</param>
public sealed record LmStudioLoadOptions(int? ContextLength = null, int? EvalBatchSize = null, bool? OffloadKvCacheToGpu = null);

/// <summary>One resident instance and the settings reported for it.</summary>
/// <param name="Id">The exact instance ID.</param>
/// <param name="Engine">The reported runtime, when available.</param>
/// <param name="Settings">Settings reported by the native API. Omitted values remain unknown.</param>
public sealed record LmStudioLoadedInstance(string Id, string? Engine, LmStudioLoadOptions Settings);

/// <summary>An installed model and its independent resident instances.</summary>
/// <param name="Key">The installed model key.</param>
/// <param name="Type">The reported model type.</param>
/// <param name="Format">The reported file format, when available.</param>
/// <param name="SizeBytes">The reported file size, when available.</param>
/// <param name="MaxContextLength">The reported context limit, when available.</param>
/// <param name="LoadedInstances">The instances reported at the time of the observation.</param>
public sealed record LmStudioInstalledModel(string Key, string Type, string? Format, long? SizeBytes,
    int? MaxContextLength, IReadOnlyList<LmStudioLoadedInstance> LoadedInstances);

/// <summary>A timestamped observation of the native installed-model catalogue.</summary>
/// <param name="Source">The native catalogue route used.</param>
/// <param name="ObservedAt">The UTC time when the catalogue was received.</param>
/// <param name="Models">Installed models with their resident instances.</param>
public sealed record LmStudioModelInventory(Uri Source, DateTimeOffset ObservedAt, IReadOnlyList<LmStudioInstalledModel> Models);

/// <summary>Identifies native download states.</summary>
public enum LmStudioDownloadState
{
    /// <summary>The engine is downloading the model.</summary>
    Downloading,
    /// <summary>The engine has paused the download.</summary>
    Paused,
    /// <summary>The engine completed the download.</summary>
    Completed,
    /// <summary>The engine failed the download.</summary>
    Failed,
    /// <summary>The model was already downloaded and no new job was created.</summary>
    AlreadyDownloaded
}

/// <summary>A point-in-time report from the native download or download status route.</summary>
/// <param name="JobId">The job ID, when the engine created a job.</param>
/// <param name="State">The engine's download state.</param>
/// <param name="DownloadedBytes">Reported bytes downloaded, when available.</param>
/// <param name="TotalBytes">Reported total bytes, when available.</param>
/// <param name="Source">The native route used.</param>
/// <param name="ObservedAt">The UTC time when the report was received.</param>
public sealed record LmStudioDownloadProgress(string? JobId, LmStudioDownloadState State,
    long? DownloadedBytes, long? TotalBytes, Uri Source, DateTimeOffset ObservedAt);

/// <summary>The engine acknowledgement and independent observation after a residence change.</summary>
/// <param name="InstanceId">The exact acknowledged instance ID.</param>
/// <param name="AppliedSettings">Settings echoed by the load route, when available.</param>
/// <param name="Inventory">A separately fetched catalogue, when the observation succeeded.</param>
/// <param name="DesiredStateObserved">Whether that catalogue showed the requested effect, or null if unavailable.</param>
/// <param name="ObservationError">The failure classification if the follow-up observation failed.</param>
public sealed record LmStudioResidenceResult(string InstanceId, LmStudioLoadOptions? AppliedSettings,
    LmStudioModelInventory? Inventory, bool? DesiredStateObserved, OdAiErrorKind? ObservationError = null);
