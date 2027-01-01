using System;
using Avalonia.Controls;
using Avalonia.Input;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// The panel on the right of the panes: its header, and the one view it holds.
/// </summary>
public partial class SidePanelView : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SidePanelView"/> class.
    /// </summary>
    public SidePanelView()
    {
        InitializeComponent();
        KeyDown += OnKeyDown;
    }

    /// <summary>
    /// Raised when Escape is pressed in the panel: the user is done with it.
    /// </summary>
    internal event EventHandler? LeaveRequested;

    /// <summary>
    /// Gets the Markdown preview.
    /// </summary>
    internal MarkdownPreviewView MarkdownView => MarkdownPreview;

    /// <summary>
    /// Gives the keyboard to what the panel holds.
    /// </summary>
    internal void FocusContent() => MarkdownPreview.FocusContent();

    // Bubbled up from the view: what has its own use for Esc takes it first.
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if ((e.Key == Key.Escape) && (e.KeyModifiers == KeyModifiers.None) && !e.Handled)
        {
            e.Handled = true;
            LeaveRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
