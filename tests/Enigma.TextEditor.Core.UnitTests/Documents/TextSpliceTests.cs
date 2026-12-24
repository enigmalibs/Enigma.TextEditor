using System;
using Enigma.TextEditor.Core.Documents;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Documents;

/// <summary>
/// Tests for the one replacement that turns a text into another.
/// </summary>
public sealed class TextSpliceTests
{
    public static TheoryData<string, string, int, int, string> Pairs => new()
    {
        // The same text, and no text at all.
        { "one\ntwo\n", "one\ntwo\n", 8, 0, "" },
        { "", "", 0, 0, "" },

        // An append, with and without a final line break before it.
        { "one\n", "one\ntwo\n", 4, 0, "two\n" },
        { "one", "one\ntwo", 3, 0, "\ntwo" },

        // An append that repeats what is there: at the end, not at the start.
        { "ab\n", "ab\nab\n", 3, 0, "ab\n" },
        { "aaa", "aaaaa", 3, 0, "aa" },

        // Cut short, down to nothing.
        { "one\ntwo\n", "one\n", 4, 4, "" },
        { "ab\nab\n", "ab\n", 3, 3, "" },
        { "one\n", "", 0, 4, "" },

        // A change in the middle, at the start, and from nothing.
        { "one two three", "one 2 three", 4, 3, "2" },
        { "one two three", "one three", 5, 4, "" },
        { "two\n", "one\ntwo\n", 0, 0, "one\n" },
        { "", "one\n", 0, 0, "one\n" },

        // Nothing in common.
        { "abc", "xyz!", 0, 3, "xyz!" },
    };

    [Theory]
    [MemberData(nameof(Pairs))]
    public void Between_FindsTheRunThatDiffers(string before, string after, int offset, int removalLength, string inserted)
    {
        TextSplice splice = TextSplice.Between(before, after);

        Assert.Equal(new TextSplice(offset, removalLength, inserted), splice);
        Assert.Equal(before == after, splice.IsEmpty);
        Assert.Equal(after, before.Remove(splice.Offset, splice.RemovalLength).Insert(splice.Offset, splice.Inserted));
    }

    [Fact]
    public void ADefaultSplice_IsEmpty() => Assert.True(default(TextSplice).IsEmpty);

    [Fact]
    public void ItsArguments_AreChecked()
    {
        Assert.Throws<ArgumentNullException>(() => TextSplice.Between(null!, "x"));
        Assert.Throws<ArgumentNullException>(() => TextSplice.Between("x", null!));
    }
}
