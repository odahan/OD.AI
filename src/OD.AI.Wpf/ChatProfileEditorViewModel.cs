using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace OD.AI.Wpf;

/// <summary>Edits an explicit persistent chat profile for an application-owned context.</summary>
public sealed partial class ChatProfileEditorViewModel : ObservableObject
{
    private static readonly IReadOnlyList<ChatAuthentication> Anonymous = Array.AsReadOnly(new[] { ChatAuthentication.None });
    private static readonly IReadOnlyList<ChatAuthentication> ApiKey = Array.AsReadOnly(new[] { ChatAuthentication.ApiKey });
    private static readonly IReadOnlyList<ChatAuthentication> Account = Array.AsReadOnly(new[] { ChatAuthentication.AccountSession });
    private static readonly IReadOnlyList<ChatAuthentication> Compatible =
        Array.AsReadOnly(new[] { ChatAuthentication.None, ChatAuthentication.ApiKey });

    private readonly OdAiContext _context;
    private ChatProfile? _loaded;
    private CancellationTokenSource? _active;

    /// <summary>Creates an editor for the providers enabled by the host.</summary>
    public ChatProfileEditorViewModel(OdAiContext context, IEnumerable<ChatProvider> providers)
    {
        if (context is null)
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Supply an OD.AI context for the profile editor.");
        if (providers is null)
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Supply the providers for the profile editor.");
        _context = context;
        ChatProvider[] requested = providers.Distinct().ToArray();
        if (requested.Length == 0 || requested.Any(provider => !Enum.IsDefined(provider)))
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Select at least one supported provider.");

        Providers = Array.AsReadOnly(requested.Where(provider => provider != ChatProvider.ChatGptAccount || context.IsChatGptAccountEnabled).ToArray());
        if (Providers.Count > 0)
            Provider = Providers[0];
        LoadCommand = new AsyncRelayCommand(token => RunAsync(LoadAsync, token), CanStart);
        SaveCommand = new AsyncRelayCommand(token => RunAsync(SaveAsync, token), CanStart);
        TestCommand = new AsyncRelayCommand(token => RunAsync(TestAsync, token), CanStart);
        DiscoverCommand = new AsyncRelayCommand(token => RunAsync(DiscoverAsync, token), CanStart);
        CancelCommand = new RelayCommand(() => _active?.Cancel(), () => _active is not null);
    }

    /// <summary>Gets the providers supplied by the host.</summary>
    public IReadOnlyList<ChatProvider> Providers { get; }

    /// <summary>Gets the supported authentication choices.</summary>
    public IReadOnlyList<ChatAuthentication> Authentications => Provider switch
    {
        ChatProvider.Ollama => Anonymous,
        ChatProvider.ChatGptAccount => Account,
        ChatProvider.OpenAiCompatible => Compatible,
        _ => ApiKey
    };

    /// <summary>Gets the command that recalls a persistent alias.</summary>
    public IAsyncRelayCommand LoadCommand { get; }

    /// <summary>Gets the command that validates and saves the current target.</summary>
    public IAsyncRelayCommand SaveCommand { get; }

    /// <summary>Gets the command that checks the connection.</summary>
    public IAsyncRelayCommand TestCommand { get; }

    /// <summary>Gets the command that retrieves a catalogue.</summary>
    public IAsyncRelayCommand DiscoverCommand { get; }

    /// <summary>Gets the command that cancels the current operation.</summary>
    public IRelayCommand CancelCommand { get; }

    /// <summary>Gets or sets the persistent profile alias.</summary>
    [ObservableProperty] public partial string Alias { get; set; } = string.Empty;

    /// <summary>Gets or sets the selected provider.</summary>
    [ObservableProperty] public partial ChatProvider Provider { get; set; }

    /// <summary>Gets or sets the endpoint text.</summary>
    [ObservableProperty] public partial string Endpoint { get; set; } = string.Empty;

    /// <summary>Gets or sets the manually entered or discovered model identifier.</summary>
    [ObservableProperty] public partial string Model { get; set; } = string.Empty;

    /// <summary>Gets or sets the authentication mode.</summary>
    [ObservableProperty] public partial ChatAuthentication Authentication { get; set; }

    /// <summary>Gets or sets the host-issued credential reference.</summary>
    [ObservableProperty] public partial string CredentialReference { get; set; } = string.Empty;

    /// <summary>Gets the current catalogue for the editor.</summary>
    [ObservableProperty] public partial IReadOnlyList<string> Models { get; private set; } = [];

    /// <summary>Gets the visible interaction status, including validation errors.</summary>
    [ObservableProperty] public partial string Status { get; private set; } = string.Empty;

    /// <summary>Gets whether the current status reports an error.</summary>
    [ObservableProperty] public partial bool HasError { get; private set; }

    /// <summary>Gets whether an operation is running.</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanEdit))]
    public partial bool IsBusy { get; private set; }

    /// <summary>Gets whether form fields may be edited.</summary>
    public bool CanEdit => !IsBusy;

    partial void OnProviderChanged(ChatProvider value)
    {
        Models = [];
        OnPropertyChanged(nameof(Authentications));
        Authentication = Authentications[0];
    }

    partial void OnEndpointChanged(string value) => Models = [];

    private bool CanStart() => _active is null;

    private async Task RunAsync(Func<CancellationToken, Task> action, CancellationToken commandToken)
    {
        if (_active is not null)
            return;

        using var operation = CancellationTokenSource.CreateLinkedTokenSource(commandToken);
        _active = operation;
        Status = "Working…";
        HasError = false;
        IsBusy = true;
        RefreshCommands();
        try
        {
            await action(operation.Token);
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested)
        {
            Status = "Cancelled.";
        }
        catch (Exception error)
        {
            HasError = true;
            Status = error is OdAiException or EditorValidationException ? error.Message : "The operation could not be completed.";
        }
        finally
        {
            _active = null;
            IsBusy = false;
            RefreshCommands();
        }
    }

    private async Task LoadAsync(CancellationToken token)
    {
        ChatProfile profile = await _context.LoadProfileAsync(Alias.Trim(), token);
        if (!Providers.Contains(profile.Target.Provider))
            throw new EditorValidationException("This profile uses a provider disabled by the application.");

        _loaded = profile;
        Alias = profile.Alias;
        Provider = profile.Target.Provider;
        Endpoint = profile.Target.Endpoint?.OriginalString ?? string.Empty;
        Model = profile.Target.Model;
        Authentication = profile.Target.Authentication;
        CredentialReference = profile.Target.CredentialReference ?? string.Empty;
        Models = [];
        Status = "Profile loaded.";
    }

    private async Task SaveAsync(CancellationToken token)
    {
        string alias = Alias.Trim();
        long? revision = _loaded?.Alias == alias ? _loaded.Revision : null;
        _loaded = await _context.SaveProfileAsync(alias, BuildTarget(requireModel: true), revision, token);
        Status = "Profile saved.";
    }

    private async Task TestAsync(CancellationToken token)
    {
        ChatTarget target = BuildTarget(requireModel: false);
        await _context.ValidateTargetAsync(target, token);
        bool reachable = await _context.TestConnectionAsync(target, token);
        HasError = !reachable;
        Status = reachable ? "Connection available." : "The provider could not be reached.";
    }

    private async Task DiscoverAsync(CancellationToken token)
    {
        ChatTarget target = BuildTarget(requireModel: false);
        await _context.ValidateTargetAsync(target, token);
        ModelCatalogue catalogue = await _context.GetModelCatalogueAsync(target, token);
        Models = catalogue.Models;
        Status = catalogue.Status == ModelCatalogueStatus.Unsupported
            ? "Catalogue unavailable. Enter a model identifier manually."
            : Models.Count == 0 ? "No models returned. You can enter an identifier manually." : "Models loaded.";
    }

    private ChatTarget BuildTarget(bool requireModel)
    {
        if (!Providers.Contains(Provider))
            throw new EditorValidationException("Select a provider enabled by the application.");

        Uri? endpoint = null;
        if (!string.IsNullOrWhiteSpace(Endpoint) && !Uri.TryCreate(Endpoint.Trim(), UriKind.Absolute, out endpoint))
            throw new EditorValidationException("Enter a valid absolute endpoint.");

        bool sameProvider = _loaded?.Target.Provider == Provider;
        string model = !requireModel && string.IsNullOrWhiteSpace(Model) ? "discovery" : Model.Trim();
        return new ChatTarget(Provider, model)
        {
            Endpoint = endpoint,
            Authentication = Authentication,
            CredentialReference = Authentication == ChatAuthentication.None ? null : CredentialReference.Trim(),
            RequestTimeout = _loaded?.Target.RequestTimeout ?? TimeSpan.FromSeconds(100),
            Defaults = sameProvider ? _loaded?.Target.Defaults : null
        };
    }

    private void RefreshCommands()
    {
        LoadCommand.NotifyCanExecuteChanged();
        SaveCommand.NotifyCanExecuteChanged();
        TestCommand.NotifyCanExecuteChanged();
        DiscoverCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
    }

    private sealed class EditorValidationException(string message) : Exception(message);
}

