using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using OD.AI.Wpf;
using Xunit;

namespace OD.AI.Wpf.Tests;

/// <summary>Exercises the editor on a WPF dispatcher with a controlled provider.</summary>
public sealed class ProfileEditorTests
{
    [Theory]
    [InlineData(ChatProvider.Claude)]
    [InlineData(ChatProvider.TypeSafe)]
    [InlineData(ChatProvider.Cohere)]
    [InlineData(ChatProvider.ElevenLabs)]
    public Task Editor_uses_api_key_authentication_for_key_only_providers(ChatProvider provider) => RunOnDispatcherAsync(async () =>
    {
        var store = new ControlledStore();
        await using var context = await OdAi.OpenAsync(new OdAiOptions { ProfileStore = store });
        var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama, provider])
        {
            Provider = provider,
            Alias = "fixture",
            Model = "fixture",
            CredentialReference = "fixture-key"
        };
        Assert.Equal(ChatAuthentication.ApiKey, editor.Authentication);
        Assert.Equal(ChatAuthentication.ApiKey, Assert.Single(editor.Authentications));
        await editor.SaveCommand.ExecuteAsync(null);
        Assert.False(editor.HasError, editor.Status);
        ChatTarget saved = store.Saved!.Target;
        Assert.Equal(provider, saved.Provider);
        Assert.Equal(ChatAuthentication.ApiKey, saved.Authentication);
        Assert.Equal("fixture-key", saved.CredentialReference);
    });

    [Fact]
    public async Task Editor_removes_disabled_account_provider_and_authentication_even_when_requested()
    {
        await using var context = await OdAi.OpenAsync();
        var editor = new ChatProfileEditorViewModel(context,
            [ChatProvider.ChatGptAccount, ChatProvider.Ollama, ChatProvider.OpenAi, ChatProvider.OpenAiCompatible]);

        Assert.Equal(new[] { ChatProvider.Ollama, ChatProvider.OpenAi, ChatProvider.OpenAiCompatible }, editor.Providers);
        Assert.DoesNotContain(ChatAuthentication.AccountSession, editor.Authentications);
    }

    [Fact]
    public Task Editor_rejects_a_stored_provider_outside_its_allowed_list_without_replacing_the_form() => RunOnDispatcherAsync(async () =>
    {
        var store = new ControlledStore();
        await using var context = await OdAi.OpenAsync(new OdAiOptions { ProfileStore = store });
        await context.SaveProfileAsync("remote", new ChatTarget(ChatProvider.OpenAiCompatible, "remote-model")
        {
            Endpoint = new Uri("https://fixture.invalid/v1/")
        });
        var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama])
        {
            Alias = "remote",
            Model = "local-model"
        };

        await editor.LoadCommand.ExecuteAsync(null);

        Assert.True(editor.HasError);
        Assert.Equal("This profile uses a provider disabled by the application.", editor.Status);
        Assert.Equal(ChatProvider.Ollama, editor.Provider);
        Assert.Equal("local-model", editor.Model);
    });

    [Fact]
    public Task Editor_validates_and_stores_a_typed_model_without_network_access() => RunOnDispatcherAsync(async () =>
    {
        int uiThread = Environment.CurrentManagedThreadId;
        var store = new ControlledStore();
        await using var context = await OdAi.OpenAsync(new OdAiOptions { ProfileStore = store });
        var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama])
        {
            Alias = "translation",
            Endpoint = "http://public.example/"
        };
        await editor.SaveCommand.ExecuteAsync(null);
        Assert.True(editor.HasError);
        Assert.Null(store.Saved);

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        editor.Endpoint = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/";
        Assert.False(listener.Pending());

        var window = new ChatProfileEditorWindow(editor, ProfileEditorTheme.Dark);
        var light = new ChatProfileEditorWindow(editor, ProfileEditorTheme.Light);
        try
        {
#pragma warning disable WPF0001
            Assert.Equal(ThemeMode.Dark, window.ThemeMode);
            Assert.Equal(ThemeMode.Light, light.ThemeMode);
#pragma warning restore WPF0001
            var alias = Assert.IsType<TextBox>(window.FindName("AliasInput"));
            var model = Assert.IsType<ComboBox>(window.FindName("ModelInput"));
            Assert.True(model.IsEditable);
            Assert.True(alias.TabIndex < model.TabIndex);
            Assert.Same(alias, FocusManager.GetFocusedElement(window));
            Assert.Same(editor, model.DataContext);
            await Dispatcher.Yield(DispatcherPriority.DataBind);
            model.SetCurrentValue(ComboBox.TextProperty, "typed-model");
            model.GetBindingExpression(ComboBox.TextProperty)!.UpdateSource();
            Assert.Equal("typed-model", editor.Model);
            await editor.SaveCommand.ExecuteAsync(null);
            Assert.False(editor.HasError, editor.Status);
            Assert.Equal("typed-model", store.Saved!.Target.Model);
            Assert.NotEqual(uiThread, store.SaveThread);
            Assert.False(listener.Pending());

            editor.Model = "temporary-edit";
            await editor.LoadCommand.ExecuteAsync(null);
            Assert.Equal("typed-model", editor.Model);
            Assert.Equal("Profile loaded.", editor.Status);
        }
        finally
        {
            light.Close();
            window.Close();
        }
    });

    [Fact]
    public Task Discovery_can_be_cancelled_and_an_unsupported_catalogue_keeps_manual_entry() => RunOnDispatcherAsync(async () =>
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var context = await OdAi.OpenAsync();
        var editor = new ChatProfileEditorViewModel(context, [ChatProvider.OpenAiCompatible])
        {
            Endpoint = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/v1/",
            Model = "manual"
        };
        Task active = editor.DiscoverCommand.ExecuteAsync(null);
        using (TcpClient waiting = await listener.AcceptTcpClientAsync(limit.Token))
        {
            Assert.True(editor.IsBusy);
            Assert.False(editor.SaveCommand.CanExecute(null));
            Assert.True(editor.CancelCommand.CanExecute(null));
            editor.CancelCommand.Execute(null);
            await active.WaitAsync(limit.Token);
        }
        Assert.Equal("Cancelled.", editor.Status);
        Assert.False(editor.IsBusy);

        active = editor.DiscoverCommand.ExecuteAsync(null);
        using (TcpClient responding = await listener.AcceptTcpClientAsync(limit.Token))
        {
            using NetworkStream stream = responding.GetStream();
            var buffer = new byte[2048];
            Assert.True(await stream.ReadAsync(buffer, limit.Token) > 0);
            Assert.Contains("GET /v1/models ", System.Text.Encoding.ASCII.GetString(buffer));
            await stream.WriteAsync("HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(), limit.Token);
            await active.WaitAsync(limit.Token);
        }
        Assert.Equal("manual", editor.Model);
        Assert.False(editor.HasError);
        Assert.Contains("manually", editor.Status);
    });

    [Fact]
    public Task Editor_selects_stored_targets_and_reports_errors_without_leaking_provider_payloads() => RunOnDispatcherAsync(async () =>
    {
        string path = Path.Combine(Path.GetTempPath(), $"odai-wpf-{Guid.NewGuid():N}.json");
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var diagnostics = new ConcurrentQueue<OdAiEvent>();
        Uri remote = new($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/v1/");
        try
        {
            await using (var context = await OdAi.OpenAsync(new()
            {
                ProfileStore = new JsonChatProfileStore(path),
                EventSink = (item, _) =>
                {
                    diagnostics.Enqueue(item);
                    return ValueTask.CompletedTask;
                }
            }))
            {
                await context.SaveProfileAsync("local", new(ChatProvider.Ollama, "local-model"));
                await context.SaveProfileAsync("remote", new(ChatProvider.OpenAiCompatible, "remote-model") { Endpoint = remote });
                var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama, ChatProvider.OpenAiCompatible]);

                editor.Alias = "local";
                await editor.LoadCommand.ExecuteAsync(null);
                Assert.Equal(ChatProvider.Ollama, editor.Provider);
                Assert.Equal("local-model", editor.Model);

                editor.Alias = "remote";
                await editor.LoadCommand.ExecuteAsync(null);
                Assert.Equal(ChatProvider.OpenAiCompatible, editor.Provider);
                Assert.Equal(remote.AbsoluteUri, editor.Endpoint);
                Assert.Equal("remote-model", editor.Model);

                editor.Alias = "missing";
                await editor.LoadCommand.ExecuteAsync(null);
                Assert.True(editor.HasError);
                Assert.Contains("does not exist", editor.Status);
                Assert.False(listener.Pending());

                editor.Alias = "remote";
                await editor.LoadCommand.ExecuteAsync(null);
                Task discovery = editor.DiscoverCommand.ExecuteAsync(null);
                using TcpClient request = await listener.AcceptTcpClientAsync(deadline.Token);
                using NetworkStream stream = request.GetStream();
                using var requestReader = new StreamReader(stream, leaveOpen: true);
                Assert.Contains("GET /v1/models ", await requestReader.ReadLineAsync(deadline.Token));
                while (await requestReader.ReadLineAsync(deadline.Token) is { Length: > 0 }) { }
                await stream.WriteAsync("HTTP/1.1 403 Forbidden\r\nContent-Length: 17\r\nConnection: close\r\n\r\nprivate-fixture!!"u8.ToArray(), deadline.Token);
                await discovery.WaitAsync(deadline.Token);

                Assert.True(editor.HasError);
                Assert.Contains("denied", editor.Status, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("private-fixture", editor.Status);
                Assert.Equal("remote-model", editor.Model);
            }

            Assert.Contains(diagnostics, value => value.Operation == OdAiOperation.LoadPersistentProfile &&
                value.Stage == OdAiStage.Failed && value.Error == OdAiErrorKind.ProfileNotFound);
            Assert.Contains(diagnostics, value => value.Operation == OdAiOperation.DiscoverModels &&
                value.Stage == OdAiStage.Failed && value.Error == OdAiErrorKind.AccessDenied);
            Assert.DoesNotContain("private-fixture", string.Join(' ', diagnostics));
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".lock");
        }
    });

    [Fact]
    public Task Connection_test_reports_invalid_targets_success_and_unavailable_provider() => RunOnDispatcherAsync(async () =>
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var context = await OdAi.OpenAsync();
        var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama]) { Endpoint = "invalid endpoint" };

        await editor.TestCommand.ExecuteAsync(null).WaitAsync(deadline.Token);
        Assert.True(editor.HasError);
        Assert.Equal("Enter a valid absolute endpoint.", editor.Status);
        Assert.False(listener.Pending());

        editor.Endpoint = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/";
        await RespondToConnectionTestAsync("200 OK");
        Assert.False(editor.HasError);
        Assert.Equal("Connection available.", editor.Status);

        await RespondToConnectionTestAsync("503 Service Unavailable");
        Assert.True(editor.HasError);
        Assert.Contains("unsuccessful HTTP status", editor.Status);
        Assert.False(listener.Pending());

        listener.Stop();
        await editor.TestCommand.ExecuteAsync(null).WaitAsync(deadline.Token);
        Assert.True(editor.HasError);
        Assert.Contains("connection failed", editor.Status);
        Assert.False(editor.IsBusy);
        Assert.True(editor.TestCommand.CanExecute(null));

        async Task RespondToConnectionTestAsync(string statusLine)
        {
            Task operation = editor.TestCommand.ExecuteAsync(null);
            using TcpClient request = await listener.AcceptTcpClientAsync(deadline.Token);
            using NetworkStream stream = request.GetStream();
            await ReadRequestHeadersAsync(stream, "GET / HTTP/1.1", deadline.Token);
            byte[] response = System.Text.Encoding.ASCII.GetBytes(
                $"HTTP/1.1 {statusLine}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(response, deadline.Token);
            await operation.WaitAsync(deadline.Token);
        }
    });

    [Fact]
    public Task Closing_the_modal_editor_cancels_active_discovery() => RunOnDispatcherAsync(async () =>
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var context = await OdAi.OpenAsync();
        var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama])
        {
            Endpoint = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/",
            Model = "manual"
        };
        var window = new ChatProfileEditorWindow(editor, ProfileEditorTheme.Dark)
        {
            ShowInTaskbar = false,
            ShowActivated = false
        };
        Task? scenario = null;
        window.Loaded += (_, _) => scenario = CloseDuringDiscoveryAsync();

        window.ShowDialog();
        await Assert.IsAssignableFrom<Task>(scenario).WaitAsync(deadline.Token);
        Assert.False(editor.IsBusy);
        Assert.False(editor.HasError);
        Assert.False(editor.CancelCommand.CanExecute(null));
        Assert.Equal("Cancelled.", editor.Status);
        Assert.Equal("manual", editor.Model);

        async Task CloseDuringDiscoveryAsync()
        {
            Task discovery = editor.DiscoverCommand.ExecuteAsync(null);
            try
            {
                using TcpClient accepted = await listener.AcceptTcpClientAsync(deadline.Token);
                using NetworkStream stream = accepted.GetStream();
                await ReadRequestHeadersAsync(stream, "GET /api/tags HTTP/1.1", deadline.Token);
                Assert.True(window.IsVisible);
                Assert.True(editor.IsBusy);
                Assert.False(editor.SaveCommand.CanExecute(null));
                window.Close();
                await discovery.WaitAsync(deadline.Token);
            }
            finally
            {
                if (window.IsVisible)
                    window.Close();
            }
        }
    });

    private static async Task ReadRequestHeadersAsync(NetworkStream stream, string requestLine, CancellationToken token)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);
        Assert.Equal(requestLine, await reader.ReadLineAsync(token));
        while (await reader.ReadLineAsync(token) is { Length: > 0 }) { }
    }

    private static async Task RunOnDispatcherAsync(Func<Task> test)
    {
        var result = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
            dispatcher.InvokeAsync(async () =>
            {
                try
                {
                    await test();
                    result.SetResult();
                }
                catch (Exception error)
                {
                    result.SetException(error);
                }
                finally
                {
                    dispatcher.InvokeShutdown();
                }
            });
            Dispatcher.Run();
        }) { IsBackground = true };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await result.Task.WaitAsync(TimeSpan.FromSeconds(20));
    }

    private sealed class ControlledStore : IChatProfileStore
    {
        internal ChatProfile? Saved { get; private set; }
        internal int SaveThread { get; private set; }

        public Task<ChatProfile?> LoadAsync(string alias, CancellationToken cancellationToken = default) =>
            Task.FromResult(Saved?.Alias == alias ? Saved : null);

        public Task<ChatProfile> SaveAsync(string alias, ChatTarget target, long? expectedRevision,
            CancellationToken cancellationToken = default)
        {
            SaveThread = Environment.CurrentManagedThreadId;
            Saved = new ChatProfile(alias, (expectedRevision ?? 0) + 1, target);
            return Task.FromResult(Saved);
        }
    }
}

