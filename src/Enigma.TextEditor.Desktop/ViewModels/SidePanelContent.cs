namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// What the panel on the right of the panes holds.
/// </summary>
public enum SidePanelContent
{
    /// <summary>
    /// Nothing: the panel is closed.
    /// </summary>
    None,

    /// <summary>
    /// The active document as Markdown.
    /// </summary>
    Markdown,

    /// <summary>
    /// The active document as its bytes.
    /// </summary>
    Hex,
}
