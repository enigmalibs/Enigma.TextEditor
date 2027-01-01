namespace Enigma.TextEditor.Core.Markdown;

/// <summary>
/// What a link of a Markdown text leads to.
/// </summary>
public enum MarkdownLinkKind
{
    /// <summary>
    /// Something the editor does not open: an address it does not know the kind of, or one on another machine's share.
    /// </summary>
    Refused,

    /// <summary>
    /// A web page or an e-mail address, which the system opens.
    /// </summary>
    Web,

    /// <summary>
    /// A heading of the same text.
    /// </summary>
    Heading,

    /// <summary>
    /// A file, by its path.
    /// </summary>
    File,
}
