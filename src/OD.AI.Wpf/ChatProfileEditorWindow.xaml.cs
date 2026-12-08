using System.Windows;
using System.Windows.Input;

namespace OD.AI.Wpf;

/// <summary>Specifies the appearance to use when opening the editor.</summary>
public enum ProfileEditorTheme
{
    /// <summary>Uses the light appearance.</summary>
    Light,
    /// <summary>Uses the dark appearance.</summary>
    Dark
}

/// <summary>A keyboard-accessible editor for an application-owned profile store.</summary>
public partial class ChatProfileEditorWindow : Window
{
    /// <summary>Creates a profile editor using the theme explicitly supplied by its host.</summary>
    public ChatProfileEditorWindow(ChatProfileEditorViewModel editor, ProfileEditorTheme theme)
    {
        if (editor is null)
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Supply a profile editor view model.");
        InitializeComponent();
#pragma warning disable WPF0001 // WPF .NET 10 exposes per-window theme selection through this API.
        ThemeMode = theme switch
        {
            ProfileEditorTheme.Light => System.Windows.ThemeMode.Light,
            ProfileEditorTheme.Dark => System.Windows.ThemeMode.Dark,
            _ => throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Select a supported profile editor theme.")
        };
#pragma warning restore WPF0001
        DataContext = editor;
        FocusManager.SetFocusedElement(this, AliasInput);
        Closed += (_, _) => editor.CancelCommand.Execute(null);
    }

    /// <summary>Opens the editor modally using the requested theme.</summary>
    public static void ShowEditor(Window? owner, ChatProfileEditorViewModel editor, ProfileEditorTheme theme)
    {
        var window = new ChatProfileEditorWindow(editor, theme);
        if (owner is not null)
            window.Owner = owner;

        window.ShowDialog();
    }
}

