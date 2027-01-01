using System;
using System.Linq;
using Enigma.TextEditor.Core.Markdown;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Extensions.Yaml;
using Markdig.Syntax;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Markdown;

/// <summary>
/// A Markdown text in blocks: where each one is, and which of them an edit leaves alone.
/// </summary>
public sealed class MarkdownTextTests
{
    private const string Sample = """
        ---
        title: Sample
        ---

        # Head *one*

        Para [a][ref] and https://example.org

        - [ ] one
        - [x] two `c`
          - [X] nested

        1. first

        > - [ ] quoted

        | a | b |
        |---|:-:|
        | 1 | 2 |

        [ref]: https://example.org/ref

        <p align="center">hi</p>

        ```cs
        var x;
        ```

        Last
        """;

    [Fact]
    public void TheBlocks_AreInOrder_EachWithItsOwnCharacters()
    {
        MarkdownText text = MarkdownText.Parse(Sample);

        Assert.Null(text.Problem);
        Assert.Equal(
            [
                typeof(YamlFrontMatterBlock), typeof(HeadingBlock), typeof(ParagraphBlock),
                typeof(ListItemBlock), typeof(ListItemBlock), typeof(ListItemBlock), typeof(QuoteBlock), typeof(Table), typeof(HtmlBlock), typeof(FencedCodeBlock), typeof(ParagraphBlock),
            ],
            text.Blocks.Select(block => block.Syntax.GetType()));

        Assert.All(text.Blocks, block => Assert.Equal(Sample[block.Start..block.End], block.Source));
        Assert.All(text.Blocks.Zip(text.Blocks.Skip(1)), pair => Assert.True(pair.First.End <= pair.Second.Start));
        Assert.Equal("# Head *one*", text.Blocks[1].Source);
        Assert.Equal("Last", text.Blocks[^1].Source);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void ATask_IsFoundFromItsBlock_WhateverTheLineEndings(string newLine)
    {
        string source = string.Join(newLine, "Intro", "", "- [ ] one", "- [x] two", "  - [X] nested", "", "> 1. [ ] quoted");
        MarkdownText text = MarkdownText.Parse(source);

        string[] markers =
        [
            .. text.Blocks.SelectMany(block => block.Syntax.Descendants().OfType<TaskList>()
                .Select(task => source.Substring(block.Start + block.DistanceTo(task), MarkdownTask.Length))),
        ];

        Assert.Equal(["[ ]", "[x]", "[X]", "[ ]"], markers);
    }

    [Fact]
    public void AnEditInOneBlock_LeavesEveryOtherOneAlone()
    {
        MarkdownText before = MarkdownText.Parse(Sample);
        MarkdownText after = MarkdownText.Parse(Sample.Replace("two `c`", "two and a half", StringComparison.Ordinal));

        Assert.Equal((4, 6), after.UnchangedSince(before));
    }

    [Fact]
    public void ABlockAddedOrRemoved_LeavesTheOthersAlone()
    {
        MarkdownText two = MarkdownText.Parse("a\n\nb");
        MarkdownText three = MarkdownText.Parse("a\n\nnew\n\nb");

        Assert.Equal((1, 1), three.UnchangedSince(two));
        Assert.Equal((1, 1), two.UnchangedSince(three));
    }

    [Fact]
    public void RepeatedBlocks_AreNotCountedTwice()
    {
        MarkdownText two = MarkdownText.Parse("same\n\nsame");
        MarkdownText three = MarkdownText.Parse("same\n\nsame\n\nsame");

        Assert.Equal((2, 0), three.UnchangedSince(two));
        Assert.Equal((2, 0), two.UnchangedSince(three));
        Assert.Equal((2, 0), two.UnchangedSince(two));
    }

    [Fact]
    public void AnItem_KnowsItsPlaceInItsList()
    {
        MarkdownText text = MarkdownText.Parse("9) nine\n9) ten\n\ntext\n\n- a\n\n- b");

        Assert.Equal(
            [
                new MarkdownListPlace("9)", 3, false, false), new MarkdownListPlace("10)", 3, false, true),
                null,
                new MarkdownListPlace(null, 0, true, false), new MarkdownListPlace(null, 0, true, true),
            ],
            text.Blocks.Select(block => block.ListPlace));
    }

    [Fact]
    public void AnItemAdded_ChangesThoseItRenumbers_AndNoOther()
    {
        MarkdownText bullets = MarkdownText.Parse("- a\n- b\n- c");
        MarkdownText numbers = MarkdownText.Parse("1. a\n1. b\n1. c");

        Assert.Equal((1, 2), MarkdownText.Parse("- a\n- new\n- b\n- c").UnchangedSince(bullets));
        Assert.Equal((1, 0), MarkdownText.Parse("1. a\n1. new\n1. b\n1. c").UnchangedSince(numbers));
    }

    [Fact]
    public void AChangedLinkDefinition_LeavesNothingAlone()
    {
        MarkdownText before = MarkdownText.Parse(Sample);
        MarkdownText after = MarkdownText.Parse(Sample.Replace("example.org/ref", "example.org/other", StringComparison.Ordinal));

        Assert.Equal((0, 0), after.UnchangedSince(before));
    }

    [Fact]
    public void ANewHeading_LeavesTheOtherBlocksAlone()
    {
        MarkdownText before = MarkdownText.Parse("# One\n\ntext");
        MarkdownText after = MarkdownText.Parse("# One\n\n## Two\n\ntext");

        Assert.Equal((1, 1), after.UnchangedSince(before));
    }

    [Fact]
    public void TheSameCharacters_ReadAsAnotherKindOfBlock_AreNotTheSame()
    {
        MarkdownText code = MarkdownText.Parse("    a");
        MarkdownText paragraph = MarkdownText.Parse("a");

        Assert.Equal((0, 0), code.UnchangedSince(paragraph));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n\n  \n")]
    [InlineData("[ref]: https://example.org")]
    [InlineData("<!-- a note\n\nto self -->")]
    public void ATextWithNothingToShow_HasNoBlock_AndNoProblem(string source)
    {
        MarkdownText text = MarkdownText.Parse(source);

        Assert.Empty(text.Blocks);
        Assert.Null(text.Problem);
    }

    [Fact]
    public void ATextNestedTooDeeply_IsAProblem_NotAFailure()
    {
        MarkdownText text = MarkdownText.Parse(new string('>', 5000) + " a");

        Assert.Empty(text.Blocks);
        Assert.Contains("nested too deeply", text.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void ATextPastTheLimit_IsAProblem()
    {
        Assert.Null(MarkdownText.Parse(new string('a', MarkdownText.MaximumLength)).Problem);
        Assert.Contains("too long", MarkdownText.Parse(new string('a', MarkdownText.MaximumLength + 1)).Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void IndexOfHeading_FindsTheBlock_ByTheAnchorGitHubGivesIt()
    {
        MarkdownText text = MarkdownText.Parse("# What is *new*?\n\ntext\n\n## Same\n\n## Same\n\n> ### Quoted\n\n- a\n- # In a list");

        Assert.Equal(0, text.IndexOfHeading("what-is-new"));
        Assert.Equal(0, text.IndexOfHeading("What-Is-New"));
        Assert.Equal(2, text.IndexOfHeading("same"));
        Assert.Equal(3, text.IndexOfHeading("same-1"));
        Assert.Equal(4, text.IndexOfHeading("quoted"));
        Assert.Equal(6, text.IndexOfHeading("in-a-list"));
        Assert.Null(text.IndexOfHeading("text"));
        Assert.Null(text.IndexOfHeading(string.Empty));
    }
}
