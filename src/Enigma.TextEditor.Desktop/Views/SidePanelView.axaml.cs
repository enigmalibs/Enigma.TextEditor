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
    /// Raised when the undo or the redo key is pressed in the panel: <see langword="true"/> for redo. A change made from
    /// the panel is taken back from there too.
    /// </summary>
    internal event EventHandler<bool>? StepRequested;

    /// <summary>
    /// Gets the Markdown preview.
    /// </summary>
    internal MarkdownPreviewView MarkdownView => MarkdownPreview;

    /// <summary>
    /// Gives the keyboard to what the panel holds.
    /// </summary>
    internal void FocusContent() => MarkdownPreview.FocusContent();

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
