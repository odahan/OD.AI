using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Exercises persistent profile isolation and consistency across failure and concurrency.</summary>
public sealed class PersistentProfileTests : IDisposable
{
    private const string Alias = "translation";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "odai-tests", Guid.NewGuid().ToString("N"));
    private string FilePath => Path.Combine(_folder, "profiles.json");

    [Fact]
    public async Task Invalid_store_path_and_null_target_report_invalid_configuration()
    {
        var invalidStore = new JsonChatProfileStore(null!);
        var validStore = new JsonChatProfileStore(FilePath);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => invalidStore.LoadAsync(Alias))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => validStore.SaveAsync(Alias, null!, null))).Kind);
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public async Task Anonymous_memory_and_persistent_targets_use_separate_entry_points()
    {
        var server = new TestServer();
        var store = new JsonChatProfileStore(FilePath);
        await using var context = await server.OpenAsync(new OdAiOptions { ProfileStore = store });

        using IChatClient direct = await context.CreateChatClientAsync(new ChatTarget(ChatProvider.Ollama, "anonymous"));
        await context.SetMemoryProfileAsync(Alias, new ChatTarget(ChatProvider.Ollama, "memory"));
        Assert.False(Directory.Exists(_folder));
        Assert.Equal(OdAiErrorKind.ProfileNotFound,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientFromStoreAsync(Alias))).Kind);
        Assert.False(Directory.Exists(_folder));

        var target = new ChatTarget(ChatProvider.Ollama, "persisted")
        {
            Defaults = new ChatOptions
            {
                Temperature = 0.2f,
                AdditionalProperties = new() { ["ollama.think"] = "medium", ["ollama.num_ctx"] = 8192 }
            }
        };
        await context.SaveProfileAsync(Alias, target);
        ChatProfile loaded = await context.LoadProfileAsync(Alias);
        Assert.Equal("medium", loaded.Target.Defaults!.AdditionalProperties!["ollama.think"]);
        Assert.Equal(8192, loaded.Target.Defaults.AdditionalProperties["ollama.num_ctx"]);
        using IChatClient memory = await context.CreateChatClientAsync(Alias);
        using IChatClient persisted = await context.CreateChatClientFromStoreAsync(Alias);
        Assert.Empty(server.Requests);

        await direct.GetResponseAsync(TestServer.Messages);
        await memory.GetResponseAsync(TestServer.Messages);
        await persisted.GetResponseAsync(TestServer.Messages);
        Assert.Equal(new[] { "anonymous", "memory", "persisted" },
            server.Requests.Select(request => request.Json().GetProperty("model").GetString()));
        var request = server.Requests.Last().Json();
        Assert.Equal("medium", request.GetProperty("think").GetString());
        Assert.Equal(8192, request.GetProperty("options").GetProperty("num_ctx").GetInt32());
    }

    [Fact]
    public async Task Writers_use_a_shared_compare_and_swap_and_honor_cancellation()
    {
        var first = new JsonChatProfileStore(FilePath);
        var second = new JsonChatProfileStore(FilePath);
        var original = new ChatTarget(ChatProvider.Ollama, "first");
        await first.SaveAsync(Alias, original, null);
        Assert.Equal(OdAiErrorKind.ProfileConflict,
            (await Assert.ThrowsAsync<OdAiException>(() => second.SaveAsync(Alias, original, null))).Kind);

        async Task<ChatProfile?> AttemptAsync(IChatProfileStore store, string name)
        {
            try { return await store.SaveAsync(Alias, original with { Model = name }, 1); }
            catch (OdAiException error) when (error.Kind == OdAiErrorKind.ProfileConflict) { return null; }
        }

        ChatProfile?[] attempts = await Task.WhenAll(AttemptAsync(first, "winner-a"), AttemptAsync(second, "winner-b"));
        ChatProfile winner = Assert.Single(attempts.OfType<ChatProfile>());
        Assert.Equal(2, winner.Revision);
        Assert.Equal(winner, await second.LoadAsync(Alias));

        using var lockFile = new FileStream(FilePath + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(80));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first.SaveAsync(Alias, original, 2, cancel.Token));
        Assert.Equal(winner, await second.LoadAsync(Alias));
    }

    [Theory]
    [InlineData("""{"schemaVersion":0,"profiles":[]}""")]
    [InlineData("""{"schemaVersion":2,"profiles":[]}""")]
    [InlineData("""{"schemaVersion":1,"profiles":[{"alias":"translation","revision":1,"model":"first","authentication":"None","timeoutTicks":10000}]}""")]
    [InlineData("""{"schemaVersion":1,"profiles":[{"alias":"translation","revision":1,"model":"first","provider":"Ollama","timeoutTicks":10000}]}""")]
    [InlineData("""{"schemaVersion":1,"profiles":[{"alias":"translation","revision":1,"provider":"Ollama","model":"first","endpoint":"https://name:key@example.com","authentication":"None","timeoutTicks":10000}]}""")]
    [InlineData("malformed")]
    public async Task Invalid_or_unsupported_documents_are_preserved(string original)
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(FilePath, original);
        var store = new JsonChatProfileStore(FilePath);

        Assert.Equal(OdAiErrorKind.InvalidProfileStore, (await Assert.ThrowsAsync<OdAiException>(() => store.LoadAsync(Alias))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidProfileStore, (await Assert.ThrowsAsync<OdAiException>(() =>
            store.SaveAsync(Alias, new ChatTarget(ChatProvider.Ollama, "new"), null))).Kind);
        Assert.Equal(original, await File.ReadAllTextAsync(FilePath));
        Assert.Empty(Directory.GetFiles(_folder, "*.tmp"));
    }

    [Fact]
    public async Task Failed_key_or_file_writes_preserve_previous_profile_and_key()
    {
        var store = new FailingStore(new JsonChatProfileStore(FilePath));
        var vault = new TestVault();
        await using var context = await OdAi.OpenAsync(new OdAiOptions { ProfileStore = store, ProfileCredentialWriter = vault });
        var target = new ChatTarget(ChatProvider.OpenAi, "test");
        ChatProfileSaveResult original = await context.SaveProfileWithApiKeyAsync(Alias, target, "old-fake-key");
        string reference = original.Profile.Target.CredentialReference!;
        string content = await File.ReadAllTextAsync(FilePath);
        Assert.DoesNotContain("old-fake-key", content);

        vault.Fail = true;
        Assert.Equal(OdAiErrorKind.CredentialUnavailable, (await Assert.ThrowsAsync<OdAiException>(() =>
            context.SaveProfileWithApiKeyAsync(Alias, target, "failed-vault-key", 1))).Kind);
        Assert.Equal(content, await File.ReadAllTextAsync(FilePath));
        Assert.Equal(reference, Assert.Single(vault.Keys).Key);

        vault.Fail = false;
        store.Fail = true;
        Assert.Equal(OdAiErrorKind.ProfileStoreUnavailable, (await Assert.ThrowsAsync<OdAiException>(() =>
            context.SaveProfileWithApiKeyAsync(Alias, target, "failed-file-key", 1))).Kind);
        Assert.Equal(content, await File.ReadAllTextAsync(FilePath));
        Assert.Equal(reference, Assert.Single(vault.Keys).Key);

        store.Fail = false;
        ChatProfileSaveResult rotated = await context.SaveProfileWithApiKeyAsync(Alias, target, "new-fake-key", 1);
        Assert.Equal(reference, rotated.PreviousCredentialReference);
        Assert.Equal("old-fake-key", vault.Keys[reference]);
        Assert.Equal("new-fake-key", vault.Keys[rotated.Profile.Target.CredentialReference!]);
        Assert.DoesNotContain("fake-key", await File.ReadAllTextAsync(FilePath));
        Assert.Equal(rotated.Profile, await context.LoadProfileAsync(Alias));
    }

    [Fact]
    public async Task Store_rejects_embedded_endpoint_credentials_and_prompt_defaults()
    {
        var store = new JsonChatProfileStore(FilePath);
        var target = new ChatTarget(ChatProvider.Ollama, "test");
        await Assert.ThrowsAsync<OdAiException>(() => store.SaveAsync(Alias,
            target with { Endpoint = new("https://example.com/?token=fake-secret") }, null));
        await Assert.ThrowsAsync<OdAiException>(() => store.SaveAsync(Alias,
            target with { Defaults = new ChatOptions { Instructions = "sensitive prompt" } }, null));
        Assert.False(Directory.Exists(_folder));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private sealed class FailingStore(IChatProfileStore inner) : IChatProfileStore
    {
        internal bool Fail { get; set; }

        public Task<ChatProfile?> LoadAsync(string alias, CancellationToken cancellationToken = default) =>
            inner.LoadAsync(alias, cancellationToken);

        public Task<ChatProfile> SaveAsync(string alias, ChatTarget target, long? expectedRevision,
            CancellationToken cancellationToken = default) =>
            Fail ? throw new IOException("Simulated file failure.") : inner.SaveAsync(alias, target, expectedRevision, cancellationToken);
    }

    private sealed class TestVault : IProfileCredentialWriter
    {
        internal Dictionary<string, string> Keys { get; } = new();
        internal bool Fail { get; set; }

        public Task StoreApiKeyAsync(string reference, string apiKey, CancellationToken cancellationToken)
        {
            Keys.Add(reference, apiKey);
            if (Fail)
                throw new IOException("Simulated vault interruption after staging.");
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string reference, CancellationToken cancellationToken)
        {
            Keys.Remove(reference);
            return Task.CompletedTask;
        }
    }
}

