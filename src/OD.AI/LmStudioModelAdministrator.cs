using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using static OD.AI.OpenAiChatResponse;

namespace OD.AI;

/// <summary>Provides explicit model administration on one LM Studio native v1 destination.</summary>
public sealed class LmStudioModelAdministrator : IAsyncDisposable
{
    private const string ModelsPath = "models";
    private const string DownloadPath = "models/download";
    private readonly Uri _endpoint;
    private readonly LmStudioMutationAuthorizer? _authorize;
    private readonly ConcurrentDictionary<Uri, byte> _mutations;
    private readonly ProviderHttpClient _http;

    internal LmStudioModelAdministrator(ResolvedTarget target, LmStudioMutationAuthorizer? authorize,
        ConcurrentDictionary<Uri, byte> mutations, Func<HttpMessageHandler> handler,
        OdAiCredentialResolver? resolver, EventPump? events)
    {
        _endpoint = target.Endpoint;
        _authorize = authorize;
        _mutations = mutations;
        _http = new(target, handler, resolver, events, "", OdAiOperation.InspectLmStudioModels,
            OdAiOperation.ReleaseLmStudioAdministration);
    }

    /// <summary>Reads installed models and their loaded instances from the native catalogue.</summary>
    public Task<LmStudioModelInventory> GetInventoryAsync(CancellationToken cancellationToken = default) =>
        _http.RunAsync(ReadInventoryAsync, cancellationToken);

    /// <summary>Requests a download by catalogue identifier or explicit HTTPS Hugging Face repository link.</summary>
    /// <remarks>The resulting job is owned by the engine and may outlive the caller's cancellation or connection.</remarks>
    public Task<LmStudioDownloadProgress> StartDownloadAsync(string source, string? quantization = null,
        CancellationToken cancellationToken = default) =>
        _http.RunAsync(OdAiOperation.DownloadLmStudioModel, token =>
        {
            RequireIdentifier(source);
            bool hasUri = Uri.TryCreate(source, UriKind.Absolute, out var uri);
            if (hasUri && (uri!.Scheme != Uri.UriSchemeHttps ||
                !uri.IdnHost.Equals("huggingface.co", StringComparison.OrdinalIgnoreCase) || !uri.IsDefaultPort ||
                uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
                uri.AbsolutePath.Trim('/').Split('/').Length != 2))
                throw Configuration("Choose an HTTPS Hugging Face repository link or a catalogue identifier.");
            if (!hasUri && !source.Split('/').All(part => part is not ("." or "..") && part.Length > 0 &&
                part.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.')))
                throw Configuration("Choose a valid LM Studio catalogue identifier.");
            if (quantization is not null && (!hasUri || !IsSegment(quantization)))
                throw Configuration("A quantization can only be specified for a Hugging Face source.");

            return MutateAsync(new(LmStudioModelOperation.Download, _endpoint, source, Quantization: quantization),
                async ct =>
                {
                    using JsonDocument document = await ReadJsonAsync(HttpMethod.Post, DownloadPath,
                        new { model = source, quantization }, ct).ConfigureAwait(false);
                    return ReadDownload(document.RootElement, DownloadPath);
                }, token);
        }, cancellationToken);

    /// <summary>Reads the progress of an exact job. Cancellation stops the local read.</summary>
    public Task<LmStudioDownloadProgress> GetDownloadStatusAsync(string jobId, CancellationToken cancellationToken = default) =>
        _http.RunAsync(OdAiOperation.InspectLmStudioDownload, async token =>
        {
            if (!IsSegment(jobId))
                throw Configuration("Choose a valid LM Studio download job identifier.");
            string route = DownloadPath + "/status/" + jobId;
            using JsonDocument document = await ReadJsonAsync(HttpMethod.Get, route, null, token).ConfigureAwait(false);
            LmStudioDownloadProgress progress = ReadDownload(document.RootElement, route);
            return progress.JobId == jobId ? progress : throw IdentityMismatch();
        }, cancellationToken);

    /// <summary>Loads the exact installed model key and checks the acknowledged instance in a fresh catalogue.</summary>
    /// <remarks>If waiting is interrupted, reread the catalogue before making another residence change.</remarks>
    public Task<LmStudioResidenceResult> LoadAsync(string modelKey, LmStudioLoadOptions? options = null,
        CancellationToken cancellationToken = default) =>
        _http.RunAsync(OdAiOperation.LoadLmStudioModel, token =>
        {
            RequireIdentifier(modelKey);
            if (options?.ContextLength is <= 0 || options?.EvalBatchSize is <= 0)
                throw Configuration("Load context and batch size must be positive.");

            return MutateAsync(new(LmStudioModelOperation.Load, _endpoint, modelKey, options), async ct =>
            {
                LmStudioModelInventory before = await ReadInventoryAsync(ct).ConfigureAwait(false);
                LmStudioInstalledModel model = before.Models.SingleOrDefault(entry => entry.Key == modelKey)
                    ?? throw new OdAiException(OdAiErrorKind.ModelNotFound, "The exact LM Studio model key is not installed.");
                if (options?.ContextLength is int requested && model.MaxContextLength is int limit && requested > limit)
                    throw Configuration("The requested context exceeds the reported model limit.");
                if ((options?.EvalBatchSize is not null || options?.OffloadKvCacheToGpu is not null) &&
                    (model.Type == "embedding" || model.Format == "mlx"))
                    throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, "These load settings require a compatible llama.cpp model.");

                using JsonDocument document = await ReadJsonAsync(HttpMethod.Post, "models/load", new
                {
                    model = modelKey,
                    context_length = options?.ContextLength,
                    eval_batch_size = options?.EvalBatchSize,
                    offload_kv_cache_to_gpu = options?.OffloadKvCacheToGpu,
                    echo_load_config = true
                }, ct).ConfigureAwait(false);
                JsonElement root = document.RootElement;
                if (String(root, "status") != "loaded")
                    throw InvalidResponse();
                string instance = ReadIdentifier(root, "instance_id");
                LmStudioLoadOptions? applied = TryProperty(root, "load_config", out var config) ? ReadSettings(config) : null;
                return await ObserveAsync(instance, applied,
                    inventory => inventory.Models.Any(entry => entry.Key == modelKey &&
                        entry.LoadedInstances.Any(loaded => loaded.Id == instance)), ct).ConfigureAwait(false);
            }, token);
        }, cancellationToken);

    /// <summary>Unloads the exact resident instance ID and checks its absence in a fresh catalogue.</summary>
    /// <remarks>If waiting is interrupted, reread the catalogue before making another residence change.</remarks>
    public Task<LmStudioResidenceResult> UnloadAsync(string instanceId, CancellationToken cancellationToken = default) =>
        _http.RunAsync(OdAiOperation.UnloadLmStudioModel, token =>
        {
            RequireIdentifier(instanceId);
            return MutateAsync(new(LmStudioModelOperation.Unload, _endpoint, instanceId), async ct =>
            {
                LmStudioModelInventory before = await ReadInventoryAsync(ct).ConfigureAwait(false);
                if (!ContainsInstance(before, instanceId))
                    throw new OdAiException(OdAiErrorKind.ModelNotFound, "The exact LM Studio instance is not resident.");
                using JsonDocument document = await ReadJsonAsync(HttpMethod.Post, "models/unload",
                    new { instance_id = instanceId }, ct).ConfigureAwait(false);
                if (ReadIdentifier(document.RootElement, "instance_id") != instanceId)
                    throw IdentityMismatch();
                return await ObserveAsync(instanceId, null, inventory => !ContainsInstance(inventory, instanceId), ct)
                    .ConfigureAwait(false);
            }, token);
        }, cancellationToken);

    /// <summary>Releases the administration connection and cancels local operations.</summary>
    public ValueTask DisposeAsync() => _http.DisposeAsync();

    private async Task<T> MutateAsync<T>(LmStudioMutationRequest request, Func<CancellationToken, Task<T>> action,
        CancellationToken token)
    {
        if (!_mutations.TryAdd(_endpoint, 0))
            throw new OdAiException(OdAiErrorKind.AdministrationBusy, "Another LM Studio write is active in this context.");
        try
        {
            bool granted = false;
            if (_authorize is not null)
            {
                try { granted = await _authorize(request, token).AsTask().WaitAsync(token).ConfigureAwait(false); }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                catch (Exception) { throw Denied(); }
            }
            if (!granted)
                throw Denied();
            token.ThrowIfCancellationRequested();
            return await action(token).ConfigureAwait(false);
        }
        finally
        {
            _mutations.TryRemove(_endpoint, out _);
        }
    }

    private async Task<LmStudioResidenceResult> ObserveAsync(string instanceId, LmStudioLoadOptions? settings,
        Func<LmStudioModelInventory, bool> observe, CancellationToken token)
    {
        try
        {
            LmStudioModelInventory inventory = await ReadInventoryAsync(token).ConfigureAwait(false);
            return new(instanceId, settings, inventory, observe(inventory));
        }
        catch (OdAiException error)
        {
            return new(instanceId, settings, null, null, error.Kind);
        }
        catch (JsonException)
        {
            return new(instanceId, settings, null, null, OdAiErrorKind.InvalidResponse);
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            return new(instanceId, settings, null, null, OdAiErrorKind.Transport);
        }
    }

    private async Task<LmStudioModelInventory> ReadInventoryAsync(CancellationToken token)
    {
        using JsonDocument document = await ReadJsonAsync(HttpMethod.Get, ModelsPath, null, token).ConfigureAwait(false);
        var models = new List<LmStudioInstalledModel>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement entry in ReadArray(document.RootElement, "models").EnumerateArray())
        {
            token.ThrowIfCancellationRequested();
            string key = ReadIdentifier(entry, "key");
            if (!keys.Add(key))
                throw InvalidResponse();

            var instances = new List<LmStudioLoadedInstance>();
            foreach (JsonElement loaded in ReadArray(entry, "loaded_instances").EnumerateArray())
            {
                string id = ReadIdentifier(loaded, "id");
                if (!ids.Add(id))
                    throw InvalidResponse();
                TryProperty(loaded, "config", out var config);
                instances.Add(new(id, String(loaded, "engine"), ReadSettings(config)));
            }
            models.Add(new(key, ReadIdentifier(entry, "type"), String(entry, "format"), Count(entry, "size_bytes"),
                PositiveInt(entry, "max_context_length"), instances.AsReadOnly()));
        }
        return new(new Uri(_endpoint, ModelsPath), DateTimeOffset.UtcNow, models.AsReadOnly());
    }

    private LmStudioDownloadProgress ReadDownload(JsonElement root, string route)
    {
        LmStudioDownloadState state = String(root, "status") switch
        {
            "downloading" => LmStudioDownloadState.Downloading,
            "paused" => LmStudioDownloadState.Paused,
            "completed" => LmStudioDownloadState.Completed,
            "failed" => LmStudioDownloadState.Failed,
            "already_downloaded" => LmStudioDownloadState.AlreadyDownloaded,
            _ => throw InvalidResponse()
        };
        string? job = String(root, "job_id");
        if ((state != LmStudioDownloadState.AlreadyDownloaded || job is not null) && !IsSegment(job))
            throw InvalidResponse();
        return new(job, state, Count(root, "downloaded_bytes"), Count(root, "total_size_bytes"),
            new Uri(_endpoint, route), DateTimeOffset.UtcNow);
    }

    private Task<JsonDocument> ReadJsonAsync(HttpMethod method, string path, object? body, CancellationToken token) =>
        _http.SendAsync(method, path, body is null ? null : ProviderHttpClient.CreateJsonContent(body),
            ProviderHttpClient.ReadJsonAsync, ClassifyAsync, token);

    private static async Task<OdAiException> ClassifyAsync(HttpResponseMessage response, CancellationToken token)
    {
        HttpStatusCode code = response.StatusCode;
        if (code == HttpStatusCode.NotFound)
        {
            try
            {
                using JsonDocument body = await ProviderHttpClient.ReadJsonAsync(response, token).ConfigureAwait(false);
                if (ErrorCode(body.RootElement) is "model_not_found" or "job_not_found")
                    return new(OdAiErrorKind.ModelNotFound, "LM Studio could not find the requested model, instance, or job.", code);
            }
            catch (JsonException) { }
        }
        return code switch
        {
            HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented =>
                new(OdAiErrorKind.CapabilityUnsupported, "The destination does not expose this LM Studio native route.", code),
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                new(OdAiErrorKind.AccessDenied, "LM Studio denied access to the native API.", code),
            HttpStatusCode.Conflict or HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable =>
                new(OdAiErrorKind.AdministrationBusy, "The LM Studio server reported contention or is unavailable.", code),
            _ => new(OdAiErrorKind.ProviderFailure, "LM Studio returned an unsuccessful HTTP status.", code)
        };
    }

    private static bool ContainsInstance(LmStudioModelInventory inventory, string id) =>
        inventory.Models.Any(model => model.LoadedInstances.Any(instance => instance.Id == id));

    private static LmStudioLoadOptions ReadSettings(JsonElement config) =>
        new(PositiveInt(config, "context_length"), PositiveInt(config, "eval_batch_size"),
            TryProperty(config, "offload_kv_cache_to_gpu", out var offload) &&
                offload.ValueKind is JsonValueKind.True or JsonValueKind.False ? offload.GetBoolean() : null);

    private static JsonElement ReadArray(JsonElement root, string field) =>
        TryProperty(root, field, out var array) && array.ValueKind == JsonValueKind.Array ? array : throw InvalidResponse();

    private static string ReadIdentifier(JsonElement root, string field) =>
        String(root, field) is { } value && IsIdentifier(value) ? value : throw InvalidResponse();

    private static long? Count(JsonElement root, string field) =>
        TryProperty(root, field, out var value) && value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt64(out long count) && count >= 0 ? count : null;

    private static int? PositiveInt(JsonElement root, string field) =>
        Count(root, field) is > 0 and <= int.MaxValue and long count ? (int)count : null;

    private static bool IsIdentifier(string? value) =>
        value is { Length: > 0 } && !value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c));

    private static bool IsSegment(string? value) =>
        value is { Length: > 0 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-');

    private static void RequireIdentifier(string value)
    {
        if (!IsIdentifier(value))
            throw Configuration("Choose an exact LM Studio identifier.");
    }

    private static OdAiException Configuration(string message) => new(OdAiErrorKind.InvalidConfiguration, message);
    private static OdAiException Denied() => new(OdAiErrorKind.AccessDenied, "The host did not authorize this LM Studio operation.");
    private static OdAiException InvalidResponse() => new(OdAiErrorKind.InvalidResponse, "LM Studio returned an invalid administration response.");
    private static OdAiException IdentityMismatch() => new(OdAiErrorKind.ModelIdentityMismatch, "The returned LM Studio identifier differs from the requested identifier.");
}
