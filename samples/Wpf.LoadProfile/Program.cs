using OD.AI;
using OD.AI.Wpf;
using SampleSupport;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is not [var file, var alias])
            return WpfSampleHost.Usage("Wpf.LoadProfile <file> <alias>");

        return WpfSampleHost.Run(async () =>
        {
            await using var context = await OdAi.OpenAsync(new OdAiOptions
            {
                ProfileStore = new JsonChatProfileStore(file)
            });
            var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama]) { Alias = alias };
            WpfSampleHost.Show("Load a profile", editor,
                WpfSampleHost.Button("Load profile", nameof(editor.LoadCommand)), WpfSampleHost.Text(nameof(editor.Model)));
        });
    }
}
