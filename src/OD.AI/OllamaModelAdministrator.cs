using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using static OD.AI.OpenAiChatResponse;

namespace OD.AI;

/// <summary>Provides opt-in administration of one tagged model on a fixed native Ollama destination.</summary>
public sealed partial class OllamaModelAdministrator : IAsyncDisposable
{
    private const string InstalledPath = "api/tags";
    private const string ResidentPath = "api/ps";
    private const string ShowPath = "api/show";
    private static readonly CapabilityAssessment Documented = new(CapabilityStatus.Supported,
        "Documented for Ollama 0.40.18. Availability on the selected engine is established by the operation.");
    private readonly ResolvedTarget _target;
    private readonly OllamaMutationAuthorizer? _authorize;
    private readonly ConcurrentDictionary<Uri, byte> _mutations;
    private readonly ProviderHttpClient _http;

    internal OllamaModelAdministrator(ResolvedTarget target, OllamaMutationAuthorizer? authorize,
        ConcurrentDictionary<Uri, byte> mutations, Func<HttpMessageHandler> handler, EventPump? events)
    {
        if (target.Model.Length > 256 || !(ModelTag().IsMatch(target.Model) || HuggingFaceModel().IsMatch(target.Model)))
            throw Configuration("Use an explicit Ollama model:tag, namespace/model:tag, or a Hugging Face model reference.");
        _target = target;
        _authorize = authorize;
        _mutations = mutations;
        _http = new(target, handler, null, events, "", OdAiOperation.InspectOllamaModels, OdAiOperation.ReleaseOllamaAdministration);
    }

    /// <summary>Describes the separate operations and shared-engine isolation before any write.</summary>
    public OllamaAdministrationCapabilities Capabilities { get; } = new(Documented, Documented, Documented,
        new(CapabilityStatus.Unsupported, "Ollama does not guarantee isolation from other engine consumers."));

    /// <summary>Reads the engine version without changing its state.</summary>
    public Task<string> GetEngineVersionAsync(CancellationToken cancellationToken = default) =>
        _http.RunAsync(async token =>
        {
            using JsonDocument response = await ReadJsonAsync(HttpMethod.Get, "api/version", null, token).ConfigureAwait(false);
            return String(response.RootElement, "version") is { Length: > 0 } version ? version : throw InvalidResponse();
        }, cancellationToken);

    /// <summary>Reads installed and resident models independently with route and observation timestamps.</summary>
    public Task<OllamaModelInventory> GetInventoryAsync(CancellationToken cancellationToken = default) =>
        _http.RunAsync(ReadInventoryAsync, cancellationToken);

    /// <summary>Reads separate installed and resident states and adds available model metadata.</summary>
    public Task<OllamaModelInspection> InspectAsync(CancellationToken cancellationToken = default) =>
        _http.RunAsync(async token =>
        {
            OllamaModelObservation state = Observe(await ReadInventoryAsync(token).ConfigureAwait(false));
            OllamaModelDetails? details = state.Installed == OllamaModelPresence.Absent
                ? null : await TryShowAsync(token).ConfigureAwait(false);
            return new OllamaModelInspection(state, details);
        }, cancellationToken);

    /// <summary>Downloads the selected tag with optional per-layer progress. Cancellation only stops local waiting.</summary>
    /// <param name="progress">Optional progress observer called as Ollama reports status.</param>
    /// <param name="expectedDigest">Expected manifest SHA-256, when an exact digest is required.</param>
    /// <param name="cancellationToken">Cancels the local operation. Ollama may continue a shared download.</param>
    public Task<OllamaMutationResult> PullAsync(IProgress<OllamaPullProgress>? progress = null, string? expectedDigest = null,
        CancellationToken cancellationToken = default) =>
        MutateAsync(OllamaModelOperation.Pull, OdAiOperation.PullOllamaModel, null, expectedDigest,
            token => PullCoreAsync(progress, token), cancellationToken);

    /// <summary>Requests an explicit load with optional loading context and retention.</summary>
    public Task<OllamaMutationResult> LoadAsync(OllamaLoadOptions? options = null, string? expectedDigest = null,
        CancellationToken cancellationToken = default) =>
        MutateAsync(OllamaModelOperation.Load, OdAiOperation.LoadOllamaModel, options, expectedDigest,
            token => ChangeResidencyAsync(options, unload: false, token), cancellationToken);

    /// <summary>Requests immediate expiration of the selected resident model.</summary>
    public Task<OllamaMutationResult> UnloadAsync(string? expectedDigest = null, CancellationToken cancellationToken = default) =>
        MutateAsync(OllamaModelOperation.Unload, OdAiOperation.UnloadOllamaModel, null, expectedDigest,
            token => ChangeResidencyAsync(null, unload: true, token), cancellationToken);

    /// <summary>Releases the administration connection. Engine residence is unaffected.</summary>
    public ValueTask DisposeAsync() => _http.DisposeAsync();

    private Task<OllamaMutationResult> MutateAsync(OllamaModelOperation operation, OdAiOperation trace, OllamaLoadOptions? options,
        string? expectedDigest, Func<CancellationToken, Task> send, CancellationToken cancellationToken) =>
        _http.RunAsync(trace, async token =>
        {
            if (operation == OllamaModelOperation.Pull && !ModelTag().IsMatch(_target.Model))
                throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, "Pull supports only the default Ollama registry.");
            string? digest = ValidateOptions(options, expectedDigest);
            if (!_mutations.TryAdd(_target.Endpoint, 0))
                throw new OdAiException(OdAiErrorKind.AdministrationBusy, "Another administration change is active for this endpoint in this context.");
            try
            {
                await AuthorizeAsync(operation, options, digest, token).ConfigureAwait(false);
                OllamaModelInventory before = await ReadInventoryAsync(token).ConfigureAwait(false);
                (OllamaInventoryEntry? installed, OllamaInventoryEntry? resident) = CheckBefore(operation, before, digest);
                if (operation != OllamaModelOperation.Pull)
                {
                    OllamaModelDetails? details = await TryShowAsync(token).ConfigureAwait(false);
                    if (details is null || details.IsRemote)
                        throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, "The selected tag could not be verified as a local Ollama model.");
                }
                token.ThrowIfCancellationRequested();
                await send(token).ConfigureAwait(false);
                string? observedDigest = digest;
                if (operation != OllamaModelOperation.Pull)
                    observedDigest ??= installed?.Digest ?? resident?.Digest;
                return await ObserveAfterAsync(operation, observedDigest, options, token).ConfigureAwait(false);
            }
            finally
            {
                _mutations.TryRemove(_target.Endpoint, out _);
            }
        }, cancellationToken);

    private static string? ValidateOptions(OllamaLoadOptions? options, string? digest)
    {
        if (options?.ContextLength is <= 0 ||
            options?.KeepAlive is { } duration &&
            (duration <= TimeSpan.Zero || duration > TimeSpan.FromSeconds(int.MaxValue) || duration.Ticks % TimeSpan.TicksPerSecond != 0))
            throw Configuration("Use a positive context length and positive whole seconds for retention.");
        if (digest is not null && (NormalizeDigest(digest).Length != 64 || !NormalizeDigest(digest).All(char.IsAsciiHexDigit)))
            throw Configuration("The expected manifest digest must be a SHA-256 value.");
        return digest is null ? null : NormalizeDigest(digest).ToLowerInvariant();
    }

    private async Task AuthorizeAsync(OllamaModelOperation operation, OllamaLoadOptions? options, string? digest, CancellationToken token)
    {
        if (_authorize is null)
            throw Denied();
        bool granted;
        try
        {
            var request = new OllamaMutationRequest(operation, _target.Endpoint, _target.Model, digest, Capabilities.SharedEngineIsolation, options);
            granted = await _authorize(request, token).AsTask().WaitAsync(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception) { throw Denied(); }
        if (!granted)
            throw Denied();
    }

    private (OllamaInventoryEntry?, OllamaInventoryEntry?) CheckBefore(OllamaModelOperation operation, OllamaModelInventory inventory, string? digest)
    {
        if (inventory.Installed.Models is null || inventory.Resident.Models is null)
            throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, "The engine must expose installed and resident inventories before changing a model.");
        OllamaInventoryEntry? installed = Find(inventory.Installed);
        OllamaInventoryEntry? resident = Find(inventory.Resident);
        if (operation != OllamaModelOperation.Pull && installed is null)
            throw new OdAiException(OdAiErrorKind.ModelNotFound, "The selected Ollama tag is not installed.");
        if (digest is not null && (installed is not null && !DigestEquals(digest, installed.Digest) ||
                resident is not null && !DigestEquals(digest, resident.Digest)) ||
            installed?.Digest is { } disk && resident?.Digest is { } loaded && !DigestEquals(disk, loaded))
            throw IdentityMismatch();
        return (installed, resident);
    }

    private async Task<OllamaMutationResult> ObserveAfterAsync(OllamaModelOperation operation, string? expectedDigest,
        OllamaLoadOptions? options, CancellationToken token)
    {
        OllamaModelInventory inventory;
        try
        {
            inventory = await ReadInventoryAsync(token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is OdAiException or JsonException or HttpRequestException or IOException)
        {
            var unknown = new OllamaModelInventory(Snapshot(InstalledPath, null), Snapshot(ResidentPath, null));
            OdAiErrorKind kind = error is OdAiException provider ? provider.Kind :
                error is JsonException ? OdAiErrorKind.InvalidResponse : OdAiErrorKind.Transport;
            return new(operation, Observe(unknown), null, kind);
        }
        OllamaModelObservation observation = Observe(inventory);
        OllamaInventoryEntry? installed = Find(inventory.Installed);
        OllamaInventoryEntry? resident = Find(inventory.Resident);
        if (expectedDigest is not null && (installed?.Digest is { } disk && !DigestEquals(expectedDigest, disk) ||
                resident?.Digest is { } loaded && !DigestEquals(expectedDigest, loaded)))
            return new(operation, observation, false, OdAiErrorKind.ModelIdentityMismatch);

        bool? observed = operation switch
        {
            OllamaModelOperation.Pull => IsPresent(observation.Installed),
            OllamaModelOperation.Load => IsPresent(observation.Resident),
            _ => IsPresent(observation.Resident) is bool present ? !present : null
        };
        OllamaInventoryEntry? relevant = operation == OllamaModelOperation.Load ? resident : installed;
        if (observed == true && expectedDigest is not null && relevant?.Digest is null)
            observed = null;
        if (observed == true && options?.ContextLength is int context)
            observed = resident?.ContextLength is int actual ? actual == context : null;
        return new(operation, observation, observed);
    }

    private async Task<OllamaModelInventory> ReadInventoryAsync(CancellationToken token)
    {
        OllamaInventorySnapshot installed = await ReadListAsync(InstalledPath, token).ConfigureAwait(false);
        OllamaInventorySnapshot resident = await ReadListAsync(ResidentPath, token).ConfigureAwait(false);
        return new(installed, resident);
    }

    private async Task<OllamaInventorySnapshot> ReadListAsync(string path, CancellationToken token)
    {
        try
        {
            using JsonDocument response = await ReadJsonAsync(HttpMethod.Get, path, null, token).ConfigureAwait(false);
            if (!TryProperty(response.RootElement, "models", out JsonElement models) || models.ValueKind != JsonValueKind.Array)
                throw InvalidResponse();
            var entries = new List<OllamaInventoryEntry>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (JsonElement model in models.EnumerateArray())
            {
                token.ThrowIfCancellationRequested();
                string? id = String(model, "model") ?? String(model, "name");
                if (string.IsNullOrWhiteSpace(id) || !seen.Add(CanonicalTag(id)) ||
                    String(model, "name") is { } name && CanonicalTag(name) != CanonicalTag(id))
                    throw InvalidResponse();
                DateTimeOffset? expires = TryProperty(model, "expires_at", out JsonElement expiration) &&
                    expiration.ValueKind == JsonValueKind.String && expiration.TryGetDateTimeOffset(out DateTimeOffset time) &&
                    time > DateTimeOffset.MinValue ? time : null;
                long? context = Count(model, "context_length");
                entries.Add(new(id, String(model, "digest"), Count(model, "size"), Count(model, "size_vram"),
                    context is > 0 and <= int.MaxValue ? (int)context.Value : null, expires));
            }
            return Snapshot(path, entries.AsReadOnly());
        }
        catch (OdAiException error) when (error.Kind == OdAiErrorKind.CapabilityUnsupported)
        {
            return Snapshot(path, null);
        }
    }

    private async Task<OllamaModelDetails?> TryShowAsync(CancellationToken token)
    {
        try
        {
            using JsonDocument response = await ReadJsonAsync(HttpMethod.Post, ShowPath,
                new { model = _target.Model }, token, missingModel: true).ConfigureAwait(false);
            JsonElement root = response.RootElement;
            if (root.ValueKind != JsonValueKind.Object || TryProperty(root, "error", out _))
                throw InvalidResponse();
            JsonElement? info = TryProperty(root, "model_info", out JsonElement metadata) && metadata.ValueKind == JsonValueKind.Object
                ? metadata.Clone() : null;
            IReadOnlyList<string> features = TryProperty(root, "capabilities", out JsonElement capabilities) &&
                capabilities.ValueKind == JsonValueKind.Array
                ? capabilities.EnumerateArray().Where(value => value.ValueKind == JsonValueKind.String).Select(value => value.GetString()!).ToArray()
                : [];
            bool remote = String(root, "remote_host") is { Length: > 0 } || String(root, "remote_model") is { Length: > 0 };
            if (info is null && features.Count == 0 && !remote)
                throw InvalidResponse();
            return new(info, features, remote, new(_target.Endpoint, ShowPath), DateTimeOffset.UtcNow);
        }
        catch (OdAiException error) when (error.Kind is OdAiErrorKind.ModelNotFound or OdAiErrorKind.CapabilityUnsupported)
        {
            return null;
        }
    }

    private Task PullCoreAsync(IProgress<OllamaPullProgress>? progress, CancellationToken token) =>
        _http.SendAsync(HttpMethod.Post, "api/pull", ProviderHttpClient.CreateJsonContent(new { model = _target.Model, stream = true }),
            async (response, deadline) =>
            {
                await using Stream body = await response.Content.ReadAsStreamAsync(deadline).ConfigureAwait(false);
                using var reader = new StreamReader(body);
                while (await reader.ReadLineAsync(deadline).ConfigureAwait(false) is { } line)
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;
                    using JsonDocument chunk = JsonDocument.Parse(line);
                    JsonElement root = chunk.RootElement;
                    if (TryProperty(root, "error", out _))
                        throw new OdAiException(OdAiErrorKind.ProviderFailure, "Ollama reported a pull error.");
                    if (String(root, "status") is not { Length: > 0 } status)
                        throw InvalidResponse();
                    long? total = Count(root, "total");
                    long? completed = Count(root, "completed");
                    if (total is long size && completed > size)
                        throw InvalidResponse();
                    progress?.Report(new(status, String(root, "digest"), total, completed));
                    if (status == "success")
                        return true;
                }
                throw new OdAiException(OdAiErrorKind.IncompleteResponse, "Ollama ended the pull without acknowledging completion.");
            }, ClassifyRouteAsync, token);

    private async Task ChangeResidencyAsync(OllamaLoadOptions? options, bool unload, CancellationToken token)
    {
        int? retention = unload ? 0 : options?.KeepAlive is { } duration ? (int)duration.TotalSeconds : null;
        using JsonDocument response = await ReadJsonAsync(HttpMethod.Post, "api/generate", new
        {
            model = _target.Model, prompt = "", stream = false, keep_alive = retention,
            options = options?.ContextLength is int context ? new { num_ctx = context } : null
        }, token, missingModel: true).ConfigureAwait(false);
        JsonElement root = response.RootElement;
        if (TryProperty(root, "error", out _))
            throw new OdAiException(OdAiErrorKind.ProviderFailure, "Ollama reported a residence change error.");
        if (!TryProperty(root, "done", out JsonElement done) || done.ValueKind != JsonValueKind.True ||
            String(root, "done_reason") != (unload ? "unload" : "load") || String(root, "model") is not { } model)
            throw InvalidResponse();
        if (CanonicalTag(model) != CanonicalTag(_target.Model))
            throw IdentityMismatch();
    }

    private Task<JsonDocument> ReadJsonAsync(HttpMethod method, string path, object? payload, CancellationToken token, bool missingModel = false) =>
        _http.SendAsync(method, path, payload is null ? null : ProviderHttpClient.CreateJsonContent(payload),
            ProviderHttpClient.ReadJsonAsync, missingModel ? ClassifyModelAsync : ClassifyRouteAsync, token);

    private static Task<OdAiException> ClassifyRouteAsync(HttpResponseMessage response, CancellationToken _) =>
        Task.FromResult(Classify(response.StatusCode, missingModel: false));

    private static Task<OdAiException> ClassifyModelAsync(HttpResponseMessage response, CancellationToken _) =>
        Task.FromResult(Classify(response.StatusCode, missingModel: true));

    private static OdAiException Classify(HttpStatusCode code, bool missingModel) => code switch
    {
        HttpStatusCode.NotFound when missingModel => new(OdAiErrorKind.ModelNotFound, "Ollama could not find the selected model.", code),
        HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented =>
            new(OdAiErrorKind.CapabilityUnsupported, "The engine does not expose this Ollama route.", code),
        HttpStatusCode.Conflict or HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable =>
            new(OdAiErrorKind.AdministrationBusy, "The Ollama engine reported contention or is unavailable.", code),
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => new(OdAiErrorKind.AccessDenied, "Ollama denied this operation.", code),
        _ => new(OdAiErrorKind.ProviderFailure, "Ollama returned an unsuccessful HTTP status.", code)
    };

    private OllamaInventorySnapshot Snapshot(string path, IReadOnlyList<OllamaInventoryEntry>? models) =>
        new(new(_target.Endpoint, path), DateTimeOffset.UtcNow, models);
    private OllamaModelObservation Observe(OllamaModelInventory inventory) =>
        new(_target.Model, Presence(inventory.Installed), Presence(inventory.Resident), inventory);
    private OllamaInventoryEntry? Find(OllamaInventorySnapshot snapshot) =>
        snapshot.Models?.SingleOrDefault(entry => CanonicalTag(entry.Model) == CanonicalTag(_target.Model));
    private OllamaModelPresence Presence(OllamaInventorySnapshot snapshot) => snapshot.Models is null
        ? OllamaModelPresence.Unknown : Find(snapshot) is null ? OllamaModelPresence.Absent : OllamaModelPresence.Present;
    private static bool? IsPresent(OllamaModelPresence presence) => presence == OllamaModelPresence.Unknown
        ? null : presence == OllamaModelPresence.Present;

    private static string CanonicalTag(string id)
    {
        const string registry = "registry.ollama.ai/";
        const string huggingFace = "huggingface.co/";
        const string shortHuggingFace = "hf.co/";
        if (id.StartsWith(huggingFace, StringComparison.OrdinalIgnoreCase))
            id = shortHuggingFace + id[huggingFace.Length..];
        else if (id.StartsWith(shortHuggingFace, StringComparison.OrdinalIgnoreCase))
            id = shortHuggingFace + id[shortHuggingFace.Length..];
        if (id.StartsWith(registry, StringComparison.Ordinal))
            id = id[registry.Length..];
        if (!id.Contains('/'))
            id = "library/" + id;
        return id.LastIndexOf(':') > id.LastIndexOf('/') ? id : id + ":latest";
    }

    private static string NormalizeDigest(string digest) => digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
        ? digest[7..] : digest;
    private static bool DigestEquals(string expected, string? actual) => actual is not null &&
        string.Equals(NormalizeDigest(expected), NormalizeDigest(actual), StringComparison.OrdinalIgnoreCase);
    private static long? Count(JsonElement root, string field) => TryProperty(root, field, out JsonElement value) &&
        value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long count) && count >= 0 ? count : null;
    private static OdAiException Configuration(string message) => new(OdAiErrorKind.InvalidConfiguration, message);
    private static OdAiException Denied() => new(OdAiErrorKind.AccessDenied, "The host did not authorize this Ollama operation.");
    private static OdAiException IdentityMismatch() => new(OdAiErrorKind.ModelIdentityMismatch, "The reported Ollama model identity differs from the requested identity.");
    private static OdAiException InvalidResponse() => new(OdAiErrorKind.InvalidResponse, "Ollama returned an invalid administration response.");

    [GeneratedRegex(@"\A(?:[A-Za-z0-9_][A-Za-z0-9_-]*/)?[A-Za-z0-9_][A-Za-z0-9._-]*:[A-Za-z0-9_][A-Za-z0-9._-]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex ModelTag();

    [GeneratedRegex(@"\A(?:hf\.co|huggingface\.co)/[A-Za-z0-9_][A-Za-z0-9_-]*/[A-Za-z0-9_][A-Za-z0-9._-]*(?::[A-Za-z0-9_][A-Za-z0-9._-]*)?\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex HuggingFaceModel();
}
