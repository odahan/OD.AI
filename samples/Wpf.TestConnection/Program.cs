using OD.AI;
using OD.AI.Wpf;
using SampleSupport;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is not [var endpoint])
            return WpfSampleHost.Usage("Wpf.TestConnection <endpoint>");

        return WpfSampleHost.Run(async () =>
        {
            await using var context = await OdAi.OpenAsync();
            var editor = new ChatProfileEditorViewModel(context, [ChatProvider.OpenAiCompatible]) { Endpoint = endpoint };
            WpfSampleHost.Show("Test a connection", editor, WpfSampleHost.Button("Test connection", nameof(editor.TestCommand)));
        });
    }
}
