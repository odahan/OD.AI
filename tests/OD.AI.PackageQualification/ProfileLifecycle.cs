using System.IO;
using System.Reflection;
using Microsoft.Extensions.AI;
using OD.AI;
using OD.AI.Wpf;

internal static class ProfileLifecycle
{
    /// <summary>Verifies the installed packages and checks profile compatibility on the WPF thread.</summary>
    [STAThread]
    private static void Main(string[] args) => Run(args);

    private static void Run(string[] args)
    {
        string command = args[0];
        string version = args[1];
        string path = args[2];
        Check(VersionOf(typeof(OdAi)) == version, "Unexpected OD.AI assembly version.");
        Check(VersionOf(typeof(ChatProfileEditorViewModel)) == version, "Unexpected OD.AI.Wpf assembly version.");
        Check(Thread.CurrentThread.GetApartmentState() == ApartmentState.STA, "The WPF consumer must run in STA.");

        OdAiContext context = OdAi.OpenAsync(new OdAiOptions
        {
            ProfileStore = new JsonChatProfileStore(path),
            CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(
                new(OdAiCredentialKind.ApiKey, "fixture-key"))
        }).GetAwaiter().GetResult();
        try
        {
            var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama, ChatProvider.OpenAi]);
            Check(editor.Providers.Count == 2, "The WPF settings assembly could not initialize.");
            ChatTarget local = new(ChatProvider.Ollama, "fixture-ollama")
            {
                RequestTimeout = TimeSpan.FromSeconds(12),
                Defaults = new ChatOptions { MaxOutputTokens = 128 }
            };
            ChatTarget remote = new(ChatProvider.OpenAi, "fixture-openai")
            {
                Authentication = ChatAuthentication.ApiKey,
                CredentialReference = "fixture-reference"
            };

            if (command == "initialize")
            {
                Check(!File.Exists(path), "The lifecycle starts with a new profile file.");
                context.SaveProfileAsync("local", local).GetAwaiter().GetResult();
                context.SaveProfileAsync("remote", remote).GetAwaiter().GetResult();
            }
            else if (command is not ("upgrade" or "rollback"))
            {
                throw new InvalidOperationException("Unexpected lifecycle phase.");
            }

            VerifyProfile(context, "local", local);
            VerifyProfile(context, "remote", remote);
            Console.WriteLine($"{command}: OD.AI {version} and OD.AI.Wpf {version} loaded via NuGet. Two profiles verified and acquired.");
        }
        finally
        {
            context.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static void VerifyProfile(OdAiContext context, string alias, ChatTarget expected)
    {
        ChatProfile profile = context.LoadProfileAsync(alias).GetAwaiter().GetResult();
        ChatTarget target = profile.Target;
        Check(profile.Revision == 1 && target.Provider == expected.Provider && target.Model == expected.Model &&
            target.RequestTimeout == expected.RequestTimeout && target.Authentication == expected.Authentication &&
            target.CredentialReference == expected.CredentialReference &&
            target.Defaults?.MaxOutputTokens == expected.Defaults?.MaxOutputTokens, "A profile lost recorded settings.");
        IChatClient client = context.CreateChatClientFromStoreAsync(alias).GetAwaiter().GetResult();
        try
        {
            Check(client.GetService<ChatClientMetadata>()?.DefaultModelId == expected.Model,
                "The client did not resolve its persisted model.");
        }
        finally
        {
            ((IAsyncDisposable)client).DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static string? VersionOf(Type representative) =>
        representative.Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
