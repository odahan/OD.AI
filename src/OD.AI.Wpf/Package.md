# OD.AI.Wpf

A .NET 10 Windows WPF editor for an OD.AI persistent profile store. Open it on the host's WPF dispatcher. Keep the context alive until the editor closes.

Install the package in your WPF application project.

```shell
dotnet add package OD.AI.Wpf
```

```csharp
using OD.AI;
using OD.AI.Wpf;

await using var context = await OdAi.OpenAsync(new OdAiOptions
{
    ProfileStore = new JsonChatProfileStore(profileFile),
    CredentialResolver = ResolveHostCredentialAsync
});

var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama, ChatProvider.OpenAi]);
ChatProfileEditorWindow.ShowEditor(owner, editor, ProfileEditorTheme.Dark);
```

The model box accepts typed identifiers. Test and Discover send separate provider requests. Save validates and writes the selected profile without contacting the provider. API credentials belong to the host vault. The editor accepts the opaque reference issued by that vault.

