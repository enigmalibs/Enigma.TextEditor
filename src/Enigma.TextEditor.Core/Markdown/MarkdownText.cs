using System;
using System.Collections.Generic;
using System.Linq;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using MarkdigParser = Markdig.Markdown;

namespace Enigma.TextEditor.Core.Markdown;

/// <summary>
/// A Markdown text cut into blocks, each with its place in the text: its top-level blocks, and for a list, its items.
/// </summary>
/// <remarks>
/// <para>
/// A list is cut further because it can be the whole text, as a list of things to do is: an edit in one item then
/// leaves the others alone, and only the items on screen are laid out.
/// </para>
/// <para>
/// Read as GitHub reads a file: CommonMark with pipe tables, task lists, strikethrough, bare links and heading anchors,
/// and a YAML front matter, which is recognised so that it is not read as Markdown.
/// </para>
/// <para>
/// Immutable, and parsed without touching anything shared: <see cref="Parse"/> can run on any thread.
/// </para>
/// </remarks>
public sealed class MarkdownText
{
    /// <summary>
    /// The longest text that is parsed, in characters: far past any document written by hand, and short of what would
    /// take seconds to lay out.
    /// </summary>
    public const int MaximumLength = 1024 * 1024;

    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePreciseSourceLocation()
        .UseYamlFrontMatter()
        .UsePipeTables()
        .UseTaskLists()
        .UseEmphasisExtras(EmphasisExtraOptions.Strikethrough)
        .UseAutoLinks()
        .UseAutoIdentifiers(AutoIdentifierOptions.GitHub)
        .Build();

    // What the link definitions of the text say. They stand in one place and change how a link reads in another, so a
    // block is the same as it was only while these are.
    private readonly string _definitions;

    private MarkdownText(IReadOnlyList<MarkdownBlock> blocks, string definitions, string? problem)
    {
        Blocks = blocks;
        _definitions = definitions;
        Problem = problem;
    }

    /// <summary>
    /// Gets the text with nothing in it.
    /// </summary>
    public static MarkdownText Empty { get; } = new([], string.Empty, null);

    /// <summary>
    /// Gets what a text longer than <see cref="MaximumLength"/> is parsed to, for a caller that knows the length before
    /// it has the text.
    /// </summary>
    public static MarkdownText TooLong { get; } = new([], string.Empty, "This text is too long to be shown as Markdown: the limit is 1 million characters.");

    /// <summary>
    /// Gets the blocks, in the order of the text. Link definitions and comments show nothing and are not among them.
    /// </summary>
    public IReadOnlyList<MarkdownBlock> Blocks { get; }

    /// <summary>
    /// Gets why the text could not be parsed, ready to be shown, or <see langword="null"/> when it was.
    /// </summary>
    public string? Problem { get; }

    /// <summary>
    /// Parses a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>Its blocks — or none and a <see cref="Problem"/>, for a text too long or nested too deeply.</returns>
    public static MarkdownText Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length > MaximumLength)
        {
            return TooLong;
        }

        MarkdownDocument document;

        try
        {
            document = MarkdigParser.Parse(text, Pipeline);
        }
        catch (ArgumentException)
        {
            // How the parser refuses a text nested past its limit, which nobody writes by hand.
            return new MarkdownText([], string.Empty, "This text cannot be shown as Markdown: its elements are nested too deeply.");
        }

        List<MarkdownBlock> blocks = new(document.Count);

        foreach (Block block in document)
        {
            if (block is ListBlock list)
            {
                for (int index = 0; index < list.Count; index++)
                {
                    Add(list[index], MarkdownListPlace.Of(list, index));
                }
            }
            else if (block is not (LinkReferenceDefinitionGroup or BlankLineBlock or HtmlBlock { Type: HtmlBlockType.Comment }))
            {
                // The link definitions are gathered in one block, which has no place of its own.
                Add(block, null);
            }
        }

        return new MarkdownText(blocks, DefinitionsOf(document), null);

        void Add(Block block, MarkdownListPlace? place)
        {
            int start = Math.Clamp(block.Span.Start, 0, text.Length);
            int end = Math.Clamp(block.Span.End + 1, start, text.Length);

            if (end > start)
            {
                blocks.Add(new MarkdownBlock(block, start, text[start..end], place));
            }
        }
    }

    /// <summary>
    /// How many blocks at the start and at the end look as they did in an earlier version of the text: what an edit in
    /// the middle left alone.
    /// </summary>
    /// <param name="earlier">The earlier version.</param>
    /// <returns>
    /// The two counts, which never overlap in either version. Both are zero when a link definition changed, since any
    /// block may then look different.
    /// </returns>
    public (int Leading, int Trailing) UnchangedSince(MarkdownText earlier)
    {
        ArgumentNullException.ThrowIfNull(earlier);

        if (!string.Equals(_definitions, earlier._definitions, StringComparison.Ordinal))
        {
            return (0, 0);
        }

        int shorter = Math.Min(Blocks.Count, earlier.Blocks.Count);
        int leading = 0;

        while ((leading < shorter) && Blocks[leading].LooksLike(earlier.Blocks[leading]))
        {
            leading++;
        }

        int trailing = 0;

        while ((trailing < shorter - leading) && Blocks[^(trailing + 1)].LooksLike(earlier.Blocks[^(trailing + 1)]))
        {
            trailing++;
        }

        return (leading, trailing);
    }

    /// <summary>
    /// Finds the block a heading is in.
    /// </summary>
    /// <param name="anchor">The heading's anchor, as GitHub makes them: <c>what-is-new</c> for <c>What is new?</c>.</param>
    /// <returns>The index of its block, or <see langword="null"/> when no heading has the anchor.</returns>
    public int? IndexOfHeading(string anchor)
    {
        ArgumentNullException.ThrowIfNull(anchor);

        for (int index = 0; index < Blocks.Count; index++)
        {
            Block syntax = Blocks[index].Syntax;

            if (HasAnchor(syntax as HeadingBlock) || ((syntax is ContainerBlock container) && container.Descendants<HeadingBlock>().Any(HasAnchor)))
            {
                return index;
            }
        }

        return null;

        bool HasAnchor(HeadingBlock? heading) => string.Equals(heading?.TryGetAttributes()?.Id, anchor, StringComparison.OrdinalIgnoreCase);
    }

    // A line for each definition, in the order of the text: the first of two with one label is the one that counts.
    private static string DefinitionsOf(MarkdownDocument document)
        => string.Join('\n', document
            .Descendants<LinkReferenceDefinition>()
            .Where(definition => definition is not HeadingLinkReferenceDefinition)
            .Select(definition => $"{definition.Label}\t{definition.Url}\t{definition.Title}"));
}
