using OD.AI;
using OD.AI.Wpf;
using SampleSupport;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is not [var file, var alias, var model])
            return WpfSampleHost.Usage("Wpf.SaveProfile <file> <alias> <model>");

        return WpfSampleHost.Run(async () =>
        {
            await using var context = await OdAi.OpenAsync(new OdAiOptions
            {
                ProfileStore = new JsonChatProfileStore(file)
            });
            var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama]) { Alias = alias, Model = model };
            WpfSampleHost.Show("Save a profile", editor, WpfSampleHost.Button("Save profile", nameof(editor.SaveCommand)));
        });
    }
}
