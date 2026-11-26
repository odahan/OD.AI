using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using OD.AI.Wpf;

namespace SampleSupport;

/// <summary>Provides dispatcher lifetime and a small command panel for the WPF examples.</summary>
internal static class WpfSampleHost
{
    /// <summary>Runs one example on the WPF dispatcher and returns its exit code.</summary>
    public static int Run(Func<Task> example)
    {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        application.Startup += async (_, _) =>
        {
            int exitCode = 0;
            try
            {
                await example();
            }
            catch (Exception error)
            {
                MessageBox.Show(error.Message, "OD.AI sample error", MessageBoxButton.OK, MessageBoxImage.Error);
                exitCode = 1;
            }
            finally
            {
                application.Shutdown(exitCode);
            }
        };
        return application.Run();
    }

    /// <summary>Displays the required command-line arguments.</summary>
    public static int Usage(string command)
    {
        MessageBox.Show($"Usage: {command}", "OD.AI sample");
        return 2;
    }

    /// <summary>Displays only the controls chosen by the example and the editor status.</summary>
    public static void Show(string title, ChatProfileEditorViewModel editor, params UIElement[] controls)
    {
        var panel = new StackPanel { Margin = new Thickness(20) };
        foreach (UIElement control in controls)
            panel.Children.Add(control);
        panel.Children.Add(Text(nameof(editor.Status)));
        var window = new Window
        {
            Title = title,
            Content = panel,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            DataContext = editor
        };
        window.Closed += (_, _) => editor.CancelCommand.Execute(null);
        window.ShowDialog();
    }

    /// <summary>Creates a button bound to one editor command.</summary>
    public static Button Button(string caption, string command)
    {
        var button = new Button
        {
            Content = caption,
            Padding = new Thickness(12, 5, 12, 5),
            Margin = new Thickness(0, 0, 0, 8),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        button.SetBinding(ButtonBase.CommandProperty, new Binding(command));
        return button;
    }

    /// <summary>Displays the model IDs produced by discovery.</summary>
    public static ListBox Models()
    {
        var list = new ListBox { MaxHeight = 240, Margin = new Thickness(0, 0, 0, 8) };
        list.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(ChatProfileEditorViewModel.Models)));
        return list;
    }

    /// <summary>Displays and binds the available provider choices.</summary>
    public static ComboBox Providers()
    {
        var options = new ComboBox { Margin = new Thickness(0, 0, 0, 8) };
        options.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(ChatProfileEditorViewModel.Providers)));
        options.SetBinding(ComboBox.SelectedItemProperty, new Binding(nameof(ChatProfileEditorViewModel.Provider)));
        return options;
    }

    /// <summary>Displays one editor property.</summary>
    public static TextBlock Text(string property)
    {
        var text = new TextBlock { TextWrapping = TextWrapping.Wrap };
        text.SetBinding(TextBlock.TextProperty, new Binding(property));
        return text;
    }
}
