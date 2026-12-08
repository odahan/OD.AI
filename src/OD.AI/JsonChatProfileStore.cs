using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Persists explicit aliases in one versioned JSON file selected by the host.</summary>
public sealed class JsonChatProfileStore(string path) : IChatProfileStore
{
    private const int SchemaVersion = 1;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters =
        {
            new JsonStringEnumConverter<ChatProvider>(allowIntegerValues: false),
            new JsonStringEnumConverter<ChatAuthentication>(allowIntegerValues: false)
        }
    };

    /// <inheritdoc />
    public async Task<ChatProfile?> LoadAsync(string alias, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        ValidateAlias(alias);
        var records = await ReadAsync(ResolvePath(), cancellationToken).ConfigureAwait(false);
        return records.TryGetValue(alias, out Record? record) ? record.ToProfile() : null;
    }

    /// <inheritdoc />
    public async Task<ChatProfile> SaveAsync(string alias, ChatTarget target, long? expectedRevision,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        ValidateAlias(alias);
        if (expectedRevision is <= 0 or long.MaxValue)
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "The expected profile revision is invalid.");
        cancellationToken.ThrowIfCancellationRequested();

        ResolvedTarget validated = ResolvedTarget.Create(target, allowPrivateHttp: true, allowPrivateHttpHostNames: true);
        var options = Settings.From(validated.Defaults);
        string destination = ResolvePath();
        var newProfile = new Record(alias, checked((expectedRevision ?? 0) + 1), target.Provider, target.Model,
            target.Endpoint?.OriginalString, target.Authentication, target.CredentialReference, target.RequestTimeout.Ticks, options);

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        await using var lease = await LockAsync(destination + ".lock", cancellationToken).ConfigureAwait(false);
        var records = await ReadAsync(destination, cancellationToken).ConfigureAwait(false);
        records.TryGetValue(alias, out Record? previous);
        if (previous?.Revision != expectedRevision)
            throw new OdAiException(OdAiErrorKind.ProfileConflict, "The persistent profile has changed. Reload it before saving.");

        ChatProfile result = newProfile.ToProfile();
        records[alias] = newProfile;
        var document = new Document(SchemaVersion, records.Values.OrderBy(item => item.Alias, StringComparer.Ordinal).ToArray());
        await WriteAsync(destination, document, cancellationToken).ConfigureAwait(false);
        return result;
    }

    private static async Task<Dictionary<string, Record>> ReadAsync(string destination, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        try
        {
            await using var file = new FileStream(destination, FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, bufferSize: 4096, useAsync: true);
            Document? document = await JsonSerializer.DeserializeAsync<Document>(file, Json, token).ConfigureAwait(false);
            if (document?.SchemaVersion != SchemaVersion || document.Profiles is null)
                throw InvalidDocument();

            var records = new Dictionary<string, Record>(StringComparer.Ordinal);
            foreach (Record? record in document.Profiles)
            {
                if (record is null || !ValidAlias(record.Alias) || record.Revision < 1 ||
                    !Enum.IsDefined(record.Provider) || !Enum.IsDefined(record.Authentication) ||
                    string.IsNullOrWhiteSpace(record.Model) || record.TimeoutTicks <= 0 ||
                    !records.TryAdd(record.Alias, record))
                    throw InvalidDocument();

                _ = ResolvedTarget.Create(record.ToProfile().Target, allowPrivateHttp: true, allowPrivateHttpHostNames: true);
            }
            return records;
        }
        catch (FileNotFoundException)
        {
            return new(StringComparer.Ordinal);
        }
        catch (DirectoryNotFoundException)
        {
            return new(StringComparer.Ordinal);
        }
        catch (JsonException)
        {
            throw InvalidDocument();
        }
        catch (Exception error) when (error is UriFormatException or OdAiException { Kind: OdAiErrorKind.InvalidConfiguration })
        {
            throw InvalidDocument();
        }
    }

    private static async Task WriteAsync(string destination, Document document, CancellationToken token)
    {
        string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(file, document, Json, token).ConfigureAwait(false);
                await file.FlushAsync(token).ConfigureAwait(false);
                file.Flush(flushToDisk: true);
            }
            token.ThrowIfCancellationRequested();

            if (File.Exists(destination))
                File.Replace(temporary, destination, destinationBackupFileName: null);
            else
                File.Move(temporary, destination);
        }
        finally
        {
            // A failed write must not replace the existing snapshot.
            try { File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static async Task<FileStream> LockAsync(string path, CancellationToken token)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException error) when ((error.HResult & 0xffff) is 11 or 32 or 33)
            {
                await Task.Delay(25, token).ConfigureAwait(false);
            }
        }
    }

    private string ResolvePath()
    {
        try
        {
            return Path.GetFullPath(path);
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Choose a valid path for the persistent profile file.");
        }
    }

    private static void ValidateAlias(string alias)
    {
        if (!ValidAlias(alias))
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "A valid persistent profile alias is required.");
    }

    private static bool ValidAlias(string? alias) => !string.IsNullOrWhiteSpace(alias) &&
        alias.Length <= 128 && alias.Trim() == alias && !alias.Any(char.IsControl);

    private static OdAiException InvalidDocument() =>
        new(OdAiErrorKind.InvalidProfileStore, "The profile file is invalid or its schema is unsupported.");

    private sealed record Document(int SchemaVersion, Record[] Profiles);

    private sealed record Record(string Alias, long Revision, [property: JsonRequired] ChatProvider Provider,
        string Model, string? Endpoint, [property: JsonRequired] ChatAuthentication Authentication,
        string? CredentialReference, long TimeoutTicks, Settings? Defaults)
    {
        internal ChatProfile ToProfile() => new(Alias, Revision, new ChatTarget(Provider, Model)
        {
            Endpoint = Endpoint is null ? null : new Uri(Endpoint, UriKind.Absolute),
            Authentication = Authentication,
            CredentialReference = CredentialReference,
            RequestTimeout = TimeSpan.FromTicks(TimeoutTicks),
            Defaults = Defaults?.ToOptions()
        });
    }

    /// <summary>Stores an explicit allowlist of settings, without instructions or payload content.</summary>
    private sealed record Settings(float? Temperature, float? TopP, int? TopK, int? MaxOutputTokens,
        string[]? StopSequences, bool? OpenAiStore, JsonElement? OllamaThinking, int? OllamaContext)
    {
        internal static Settings? From(ChatOptions? options)
        {
            if (options is null)
                return null;

            if (options.Instructions is not null || options.ModelId is not null || options.Reasoning is not null ||
                options.TopK is < 0 || options.RawRepresentationFactory is not null ||
                options.ConversationId is not null || options.ContinuationToken is not null ||
                options.AllowBackgroundResponses is not null || options.AllowMultipleToolCalls is not null ||
                options.ToolMode is not null || options.Tools is not null || options.ResponseFormat is not null ||
                options.FrequencyPenalty is not null || options.PresencePenalty is not null || options.Seed is not null ||
                options.AdditionalProperties?.Keys.Any(key => key is not ("openai.store" or "ollama.think" or "ollama.num_ctx")) is true)
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "These chat options cannot be persisted as profile settings.");

            var extra = options.AdditionalProperties;
            object? thinking = extra?.TryGetValue("ollama.think", out var value) == true ? value : null;
            return new Settings(options.Temperature, options.TopP, options.TopK, options.MaxOutputTokens,
                options.StopSequences?.ToArray(),
                extra?.TryGetValue("openai.store", out var store) == true && store is bool stored ? stored : null,
                thinking is bool or string ? JsonSerializer.SerializeToElement(thinking) : null,
                extra?.TryGetValue("ollama.num_ctx", out var context) == true && context is int size ? size : null);
        }

        internal ChatOptions ToOptions()
        {
            var options = new ChatOptions
            {
                Temperature = Temperature,
                TopP = TopP,
                TopK = TopK,
                MaxOutputTokens = MaxOutputTokens,
                StopSequences = StopSequences,
                AdditionalProperties = new()
            };
            if (OpenAiStore is bool stored)
                options.AdditionalProperties["openai.store"] = stored;
            if (OllamaThinking is JsonElement thinking)
                options.AdditionalProperties["ollama.think"] = thinking.ValueKind switch
                {
                    JsonValueKind.True or JsonValueKind.False => thinking.GetBoolean(),
                    JsonValueKind.String => thinking.GetString(),
                    _ => throw InvalidDocument()
                };
            if (OllamaContext is int context)
                options.AdditionalProperties["ollama.num_ctx"] = context;
            return options;
        }
    }
}

