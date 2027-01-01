using System;
using Markdig.Syntax;

namespace Enigma.TextEditor.Core.Markdown;

/// <summary>
/// One block of a Markdown text — a heading, a paragraph, an item of a list — and where it is in that text.
/// </summary>
/// <param name="Syntax">What the parser made of it, whose positions are those of the text it was parsed from.</param>
/// <param name="Start">The offset of its first character in the text.</param>
/// <param name="Source">Its characters, as they are in the text.</param>
/// <param name="ListPlace">Its place in its list, or <see langword="null"/> when it is not an item of one.</param>
public sealed record MarkdownBlock(Block Syntax, int Start, string Source, MarkdownListPlace? ListPlace = null)
{
    /// <summary>
    /// Gets the offset just past its last character.
    /// </summary>
    public int End => Start + Source.Length;

    /// <summary>
    /// Whether another block would look the same: the same characters, read as the same kind of block, at the same place
    /// of a list. Where the two are in their texts does not matter.
    /// </summary>
    /// <param name="other">The other block.</param>
    /// <returns>Whether it would.</returns>
    /// <remarks>
    /// The kind is compared as well because it can depend on what stands before the block: three dashes are a line in
    /// one place and the start of the front matter in another.
    /// </remarks>
    public bool LooksLike(MarkdownBlock other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return (Syntax.GetType() == other.Syntax.GetType())
            && (ListPlace == other.ListPlace)
            && string.Equals(Source, other.Source, StringComparison.Ordinal);
    }

    /// <summary>
    /// How far into the block an element of its syntax starts: a distance that holds wherever the block moves to.
    /// </summary>
    /// <param name="element">An element of <see cref="Syntax"/>.</param>
    /// <returns>The distance, in characters.</returns>
    public int DistanceTo(MarkdownObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return element.Span.Start - Start;
    }
}
