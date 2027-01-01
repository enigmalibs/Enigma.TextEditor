using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Enigma.TextEditor.Core.Markdown;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Extensions.Yaml;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Block = Markdig.Syntax.Block;
using Inline = Markdig.Syntax.Inlines.Inline;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// Builds the controls that show a block of Markdown.
/// </summary>
/// <param name="fontSize">The size of the running text, which every other size and distance is a part of.</param>
/// <param name="codeFont">The font code is set in.</param>
/// <param name="imageAt">
/// Gives the image at an address, as the text has it, or <see langword="null"/> when there is none to show: its
/// description then stands in its place.
/// </param>
/// <remarks>
/// What a control is, it says with a style class — <c>mdHeading</c>, <c>mdCode</c> — and the view's styles give the
/// classes their colours, so that a change of theme reaches what is already on screen. Sizes are set here: Avalonia has
/// no unit relative to the font.
/// </remarks>
internal sealed class MarkdownRenderer(double fontSize, FontFamily codeFont, Func<string, Bitmap?> imageAt)
{
    // Headings from first to sixth, in parts of the running text.
    private static readonly double[] HeadingSizes = [1.9, 1.5, 1.25, 1.1, 1, 0.9];

    private static readonly string[] Bullets = ["•", "◦", "▪"];

    // Between two blocks, in parts of the font size.
    private const double BlockGap = 0.8;
    private const double ItemGap = 0.25;
    private const double CodeSize = 0.92;

    // What one block may take to lay out, which the window waits for: a tenth of a second or so. Blocks are virtualized,
    // but what is inside one is not, and nothing a person writes as one paragraph or one table comes near either.
    private const int MaximumSourceLength = 50_000;
    private const int MaximumTableRows = 300;
    private const int MaximumPieces = 1_000;

    /// <summary>
    /// Builds a block.
    /// </summary>
    /// <param name="block">The block.</param>
    /// <returns>Its control, with the room it keeps below it.</returns>
    public Control Render(MarkdownBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);

        if (block.Source.Length > MaximumSourceLength)
        {
            return new StackPanel
            {
                Margin = Below(BlockGap),
                Children =
                {
                    SourceText(block.Source[..MaximumSourceLength], "mdCode"),
                    Note("This part of the text is too long to be laid out. Its beginning is shown as it is written."),
                },
            };
        }

        if ((block.Syntax is ListItemBlock item) && (block.ListPlace is { } place))
        {
            Control row = ListItem(item, place, depth: 0, block);
            row.Margin = Below(place.IsLast || place.IsLoose ? BlockGap : ItemGap);

            return row;
        }

        Control control = Build(block.Syntax, depth: 0, block);

        // A heading keeps closer to what it is the heading of than to what it follows.
        control.Margin = new Thickness(0, block.Syntax is HeadingBlock ? Math.Round(fontSize * 0.4) : 0, 0, Below(BlockGap).Bottom);

        return control;
    }

    private Thickness Below(double ems) => new(0, 0, 0, Math.Round(ems * fontSize));

    // The root is the block being rendered, which a task's place is counted from.
    private Control Build(Block block, int depth, MarkdownBlock root)
        => block switch
        {
            HeadingBlock heading => Heading(heading),
            ParagraphBlock paragraph => Text(paragraph.Inline),
            YamlFrontMatterBlock frontMatter => Code(frontMatter, "mdFrontMatter"),
            CodeBlock code => Code(code, "mdCodeBlock"),
            QuoteBlock quote => new Border { Classes = { "mdQuote" }, Padding = new Thickness(fontSize, 0, 0, 0), Child = Stack(quote, BlockGap, depth, root) },
            ListBlock list => List(list, depth, root),
            ThematicBreakBlock => new Border { Classes = { "mdRule" }, Height = 1 },
            Table table => Table(table),
            HtmlBlock { Type: HtmlBlockType.Comment } => new Panel(),
            LeafBlock leaf => SourceText(leaf.Lines.ToString(), "mdHtml"),
            ContainerBlock container => Stack(container, BlockGap, depth, root),
            _ => new Panel(),
        };

    // Blocks one under the other, the gaps only between them.
    private StackPanel Stack(ContainerBlock container, double gap, int depth, MarkdownBlock root)
    {
        StackPanel stack = new() { Spacing = Math.Round(gap * fontSize) };

        foreach (Block block in container)
        {
            if (block is not (LinkReferenceDefinitionGroup or BlankLineBlock))
            {
                stack.Children.Add(Build(block, depth, root));
            }
        }

        return stack;
    }

    private Control Heading(HeadingBlock heading)
    {
        MarkdownTextBlock text = Text(heading.Inline);
        text.Classes.Add("mdHeading");
        text.FontSize = Math.Round(fontSize * HeadingSizes[Math.Clamp(heading.Level, 1, HeadingSizes.Length) - 1], 1);
        AutomationProperties.SetHeadingLevel(text, heading.Level);

        // The first two are underlined across the page, as GitHub does: they part the text in chapters.
        return heading.Level > 2
            ? text
            : new Border { Classes = { "mdHeadingLine" }, Padding = Below(0.25), Child = text };
    }

    private StackPanel List(ListBlock list, int depth, MarkdownBlock root)
    {
        StackPanel stack = new() { Spacing = Math.Round((list.IsLoose ? BlockGap : ItemGap) * fontSize) };

        for (int index = 0; index < list.Count; index++)
        {
            if (list[index] is ListItemBlock item)
            {
                stack.Children.Add(ListItem(item, MarkdownListPlace.Of(list, index), depth, root));
            }
        }

        return stack;
    }

    private Grid ListItem(ListItemBlock item, MarkdownListPlace place, int depth, MarkdownBlock root)
    {
        StackPanel content = Stack(item, place.IsLoose ? BlockGap : ItemGap, depth + 1, root);
        Control marker = TaskOf(item) is { } task ? TaskBox(task, root) : Marker(place, depth);
        Grid.SetColumn(content, 1);

        return new Grid
        {
            ColumnDefinitions =
            {
                // The longest number of the list, so that the items line up; a bullet or a box otherwise.
                new ColumnDefinition(Math.Round(fontSize * Math.Max(1.7, 0.9 + (0.62 * place.NumberLength))), GridUnitType.Pixel),
                new ColumnDefinition(1, GridUnitType.Star),
            },
            Children = { marker, content },
        };
    }

    private TextBlock Marker(MarkdownListPlace place, int depth)
        => new()
        {
            Classes = { "mdMarker" },
            Text = place.Number ?? Bullets[Math.Min(depth, Bullets.Length - 1)],
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, Math.Round(fontSize * 0.5), 0),
        };

    private MarkdownTaskBox TaskBox(TaskList task, MarkdownBlock root)
    {
        double side = Math.Round(fontSize * 1.05);
        List<Piece> name = [];
        Collect(name, task.Parent!, default);

        MarkdownTaskBox box = new(root.DistanceTo(task))
        {
            Classes = { "mdTask" },
            IsChecked = task.Checked,
            Width = side,
            Height = side,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, Math.Round(fontSize * 0.1), Math.Round(fontSize * 0.45), 0),
        };

        // The text stands beside the box rather than in it, so the box has to be told what it is about.
        AutomationProperties.SetName(box, string.Concat(name.Select(piece => piece.Text)));

        return box;
    }

    // A task's marker is the first thing its item says.
    private static TaskList? TaskOf(ListItemBlock item)
        => item.Count > 0 ? (item[0] as ParagraphBlock)?.Inline?.FirstChild as TaskList : null;

    private Border Code(LeafBlock code, string styleClass)
    {
        SelectableTextBlock text = SourceText(code.Lines.ToString(), "mdCode");
        text.TextWrapping = TextWrapping.NoWrap;

        return new Border
        {
            Classes = { styleClass },
            Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(Math.Round(fontSize * 0.8), Math.Round(fontSize * 0.6)),
                Content = text,
            },
        };
    }

    private SelectableTextBlock SourceText(string source, string styleClass)
        => new()
        {
            Classes = { styleClass },
            Text = source,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = codeFont,
            FontSize = Math.Round(fontSize * CodeSize, 1),
            IsTabStop = false,
        };

    private TextBlock Note(string text)
        => new() { Classes = { "mdNote" }, Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, Math.Round(fontSize * 0.4), 0, 0) };

    private Control Table(Table table)
    {
        int columns = table.OfType<TableRow>().Select(row => row.Count).DefaultIfEmpty(0).Max();
        Grid grid = new();

        for (int column = 0; column < columns; column++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        }

        foreach (TableRow row in table.OfType<TableRow>().Take(MaximumTableRows))
        {
            int line = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            for (int column = 0; column < row.Count; column++)
            {
                Border cell = Cell((TableCell)row[column], row.IsHeader, AlignmentOf(table, column));
                Grid.SetRow(cell, line);
                Grid.SetColumn(cell, column);
                grid.Children.Add(cell);
            }
        }

        // Wider than the panel, a table scrolls on its own rather than squeezing every column.
        Border frame = new()
        {
            Classes = { "mdTable" },
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = grid,
            },
        };

        int more = table.Count - MaximumTableRows;

        return more <= 0
            ? frame
            : new StackPanel { Children = { frame, Note(string.Create(CultureInfo.InvariantCulture, $"{more:N0} more rows are not shown.")) } };
    }

    private Border Cell(TableCell cell, bool isHeader, TextAlignment alignment)
    {
        MarkdownTextBlock text = Text((cell.Count > 0 ? cell[0] as ParagraphBlock : null)?.Inline);
        text.TextAlignment = alignment;

        // Past this a cell wraps: a sentence in a table is not one line across the screen.
        text.MaxWidth = fontSize * 28;

        Border border = new()
        {
            Classes = { "mdCell" },
            Padding = new Thickness(Math.Round(fontSize * 0.7), Math.Round(fontSize * 0.35)),
            Child = text,
        };

        if (isHeader)
        {
            border.Classes.Add("mdHeader");
        }

        return border;
    }

    private static TextAlignment AlignmentOf(Table table, int column)
        => (column < table.ColumnDefinitions.Count ? table.ColumnDefinitions[column].Alignment : null) switch
        {
            TableColumnAlign.Center => TextAlignment.Center,
            TableColumnAlign.Right => TextAlignment.Right,
            _ => TextAlignment.Left,
        };

    private MarkdownTextBlock Text(ContainerInline? inlines)
    {
        MarkdownTextBlock text = new()
        {
            Classes = { "mdText" },
            FontSize = fontSize,
            TextWrapping = TextWrapping.Wrap,

            // Read with the mouse; the keyboard goes from one checkbox to the next, not through every paragraph.
            IsTabStop = false,
        };

        if (inlines is not null)
        {
            List<Piece> pieces = [];
            Collect(pieces, inlines, default);
            int position = 0;

            foreach (Piece piece in pieces)
            {
                // An image counts as one character of the text it is in.
                int length = piece.Image is null ? piece.Text.Length : 1;
                text.Inlines!.Add(piece.Image is { } image ? Picture(image, piece.Text.ToString()) : Run(piece));

                if (piece.Look.Link is { } target)
                {
                    text.AddLink(position, length, target);
                }

                position += length;
            }
        }

        return text;
    }

    private void Collect(List<Piece> pieces, ContainerInline container, Look look)
    {
        foreach (Inline inline in container)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    // The marker of a task is shown as its box, and the space after it goes with it.
                    Add(pieces, literal.PreviousSibling is TaskList ? literal.Content.ToString().TrimStart() : literal.Content.ToString(), look);
                    break;

                case CodeInline code:
                    Add(pieces, code.Content, look with { IsCode = true });
                    break;

                case EmphasisInline emphasis:
                    Collect(pieces, emphasis, look.With(emphasis));
                    break;

                case LinkInline link:
                    AddLink(pieces, link, look);
                    break;

                case AutolinkInline autolink:
                    Add(pieces, autolink.Url, look with { Link = autolink.IsEmail ? $"mailto:{autolink.Url}" : autolink.Url });
                    break;

                case LineBreakInline lineBreak:
                    Add(pieces, lineBreak.IsHard ? "\n" : " ", look);
                    break;

                case HtmlEntityInline entity:
                    Add(pieces, entity.Transcoded.ToString(), look);
                    break;

                case HtmlInline html:
                    AddHtml(pieces, html.Tag, look);
                    break;

                case ContainerInline inner:
                    Collect(pieces, inner, look);
                    break;
            }
        }
    }

    // An image without a picture to show is its description, and leads to it. One inside a link leads where the link does.
    private void AddLink(List<Piece> pieces, LinkInline link, Look look)
    {
        string url = link.GetDynamicUrl?.Invoke() ?? link.Url ?? string.Empty;

        if (!link.IsImage)
        {
            Collect(pieces, link, look with { Link = url });

            return;
        }

        List<Piece> description = [];
        Collect(description, link, default);
        string words = string.Concat(description.Select(piece => piece.Text));

        if (imageAt(url) is { } image)
        {
            pieces.Add(new Piece(new StringBuilder(words), look, image));
        }
        else
        {
            Add(pieces, words.Length == 0 ? url : words, look with { Link = look.Link ?? url });
        }
    }

    // A tag is shown as it is written, but for the two that say nothing by themselves: a line break, and a comment.
    private static void AddHtml(List<Piece> pieces, string tag, Look look)
    {
        if (tag.StartsWith("<!--", StringComparison.Ordinal))
        {
            return;
        }

        bool isBreak = tag.StartsWith("<br", StringComparison.OrdinalIgnoreCase) && tag[3..].All(character => character is ' ' or '/' or '>');

        if (isBreak)
        {
            Add(pieces, "\n", look);
        }
        else
        {
            Add(pieces, tag, look with { IsHtml = true });
        }
    }

    // What looks the same goes together: the parser hands over a wrapped paragraph line by line, and a run for each would
    // take a text block longer to lay out than the text itself.
    private static void Add(List<Piece> pieces, string text, Look look)
    {
        if (text.Length == 0)
        {
            return;
        }

        // Past this many changes of look in one paragraph, the rest of it is plain.
        if (pieces.Count >= MaximumPieces)
        {
            look = default;
        }

        if ((pieces.Count > 0) && (pieces[^1].Look == look) && (pieces[^1].Image is null))
        {
            pieces[^1].Text.Append(text);
        }
        else
        {
            pieces.Add(new Piece(new StringBuilder(text), look));
        }
    }

    private Run Run(Piece piece)
    {
        Look look = piece.Look;
        Run run = new(piece.Text.ToString());

        if (look.IsBold)
        {
            run.FontWeight = FontWeight.SemiBold;
        }

        if (look.IsItalic)
        {
            run.FontStyle = FontStyle.Italic;
        }

        if (look.IsStruck)
        {
            run.TextDecorations = TextDecorations.Strikethrough;
        }

        if (look.IsCode || look.IsHtml)
        {
            run.FontFamily = codeFont;
            run.Classes.Add(look.IsCode ? "mdCode" : "mdHtml");
        }

        if (look.Link is not null)
        {
            run.Classes.Add("mdLink");
        }

        return run;
    }

    private static InlineUIContainer Picture(Bitmap image, string description)
    {
        Image picture = new()
        {
            Classes = { "mdImage" },
            Source = image,
            StretchDirection = StretchDirection.DownOnly,
        };
        AutomationProperties.SetName(picture, description);

        return new InlineUIContainer(picture);
    }

    // Some running text that looks the same from end to end, or an image and its description.
    private sealed record Piece(StringBuilder Text, Look Look, Bitmap? Image = null);

    // How a piece of running text looks, from everything it is inside of.
    private readonly record struct Look(bool IsBold, bool IsItalic, bool IsStruck, bool IsCode, bool IsHtml, string? Link)
    {
        public Look With(EmphasisInline emphasis)
            => emphasis switch
            {
                { DelimiterChar: '~' } => this with { IsStruck = true },
                { DelimiterCount: >= 2 } => this with { IsBold = true },
                _ => this with { IsItalic = true },
            };
    }
}
