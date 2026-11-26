using OD.AI;
using OD.AI.Wpf;
using SampleSupport;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is not [var file])
            return WpfSampleHost.Usage("Wpf.OpenEditor <file>");

        return WpfSampleHost.Run(async () =>
        {
            await using var context = await OdAi.OpenAsync(new OdAiOptions
            {
                ProfileStore = new JsonChatProfileStore(file)
            });
            var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama]);
            ChatProfileEditorWindow.ShowEditor(null, editor, ProfileEditorTheme.Dark);
        });
    }
}
