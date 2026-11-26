using OD.AI;
using OD.AI.Wpf;
using SampleSupport;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is not [var endpoint])
            return WpfSampleHost.Usage("Wpf.CancelDiscovery <endpoint>");

        return WpfSampleHost.Run(async () =>
        {
            await using var context = await OdAi.OpenAsync();
            var editor = new ChatProfileEditorViewModel(context, [ChatProvider.OpenAiCompatible]) { Endpoint = endpoint };
            WpfSampleHost.Show("Cancel model discovery", editor,
                WpfSampleHost.Button("Start discovery", nameof(editor.DiscoverCommand)),
                WpfSampleHost.Button("Cancel", nameof(editor.CancelCommand)));
        });
    }
}
