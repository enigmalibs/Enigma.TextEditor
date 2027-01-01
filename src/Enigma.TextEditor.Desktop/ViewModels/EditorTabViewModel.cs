using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// One tab of a pane: a buffer, and where this tab was left in it.
/// </summary>
/// <remarks>
/// The view state belongs to the tab rather than to the buffer, because two panes showing the same
/// buffer are two places in it.
/// </remarks>
public sealed class EditorTabViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EditorTabViewModel"/> class.
    /// </summary>
    /// <param name="document">The buffer the tab shows.</param>
    public EditorTabViewModel(DocumentViewModel document)
    {
        Document = document ?? throw new ArgumentNullException(nameof(document));
        Hex = new HexViewModel(document.Hex);
    }

    /// <summary>
    /// Gets the buffer the tab shows.
    /// </summary>
    public DocumentViewModel Document { get; }

    /// <summary>
    /// Gets where this tab is in its buffer's bytes: over nothing on a text tab.
    /// </summary>
    public HexViewModel Hex { get; }

    /// <summary>
    /// Gets or sets the caret, as an offset into the text.
    /// </summary>
    public int CaretOffset { get; set; }

    /// <summary>
    /// Gets or sets the caret's line, counted from one.
    /// </summary>
    public int CaretLine { get; set => SetProperty(ref field, value); } = 1;

    /// <summary>
    /// Gets or sets the caret's column, counted from one.
    /// </summary>
    public int CaretColumn { get; set => SetProperty(ref field, value); } = 1;

    /// <summary>
    /// Gets or sets a value indicating whether the caret was on the last line when it was last recorded: a tab left
    /// there comes back at the end when its text has grown since.
    /// </summary>
    /// <remarks>
    /// Not kept in the session: what grew while the editor was closed is not what the tab was following.
    /// </remarks>
    public bool KeepsToEnd { get; set; }

    /// <summary>
    /// Gets or sets how far the view was scrolled down.
    /// </summary>
    /// <remarks>
    /// Where the view goes back to only when <see cref="TopLine"/> is not known: with word wrap, the same offset is
    /// another line once the lines above have not been laid out yet.
    /// </remarks>
    public double VerticalScrollOffset { get; set; }

    /// <summary>
    /// Gets or sets the line at the top of the view, counted from one; 0 when it is not known.
    /// </summary>
    public int TopLine { get; set; }

    /// <summary>
    /// Gets or sets how far down <see cref="TopLine"/> the view begins.
    /// </summary>
    public double TopLineOffset { get; set; }

    /// <summary>
    /// Gets or sets how far the view was scrolled right.
    /// </summary>
    public double HorizontalScrollOffset { get; set; }
}
