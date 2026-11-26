using OD.AI;
using OD.AI.Wpf;
using SampleSupport;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        return WpfSampleHost.Run(async () =>
        {
            await using var context = await OdAi.OpenAsync();
            var editor = new ChatProfileEditorViewModel(context, [ChatProvider.Ollama, ChatProvider.OpenAiCompatible]);
            WpfSampleHost.Show("Available providers", editor, WpfSampleHost.Providers());
        });
    }
}
