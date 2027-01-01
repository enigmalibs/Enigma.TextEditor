using System;
using Avalonia.Controls;
using Avalonia.Input;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.ViewModels;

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
    /// Raised when the undo or the redo key is pressed in the panel: <see langword="true"/> for redo. A change made from
    /// the panel is taken back from there too.
    /// </summary>
    internal event EventHandler<bool>? StepRequested;

    /// <summary>
    /// Gets the Markdown preview.
    /// </summary>
    internal MarkdownPreviewView MarkdownView => MarkdownPreview;

    /// <summary>
    /// Gets the hex view.
    /// </summary>
    internal HexView HexView => HexPanel.HexView;

    /// <summary>
    /// Gives the keyboard to what the panel holds.
    /// </summary>
    internal void FocusContent()
    {
        if (DataContext is SidePanelViewModel { IsHex: true })
        {
            HexPanel.FocusContent();
        }
        else
        {
            MarkdownPreview.FocusContent();
        }
    }

    /// <summary>
    /// Hands the panel the Vim session, for the keys that move through the hex view.
    /// </summary>
    /// <param name="session">The session.</param>
    internal void Attach(IVimSession session) => HexPanel.HexView.Attach(session);

    // Bubbled up from the view: what has its own use for a key takes it first.
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        switch ((e.Key, e.KeyModifiers))
        {
            case (Key.Escape, KeyModifiers.None):
                LeaveRequested?.Invoke(this, EventArgs.Empty);
                break;

            case (Key.Z or Key.Y, KeyModifiers.Control):
                StepRequested?.Invoke(this, e.Key == Key.Y);
                break;

            default:
                return;
        }

        e.Handled = true;
    }
}
