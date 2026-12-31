using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Enigma.TextEditor.Core.Vim;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Vim;

/// <summary>
/// A count in front of a search: the same match as that many searches in a row, for the price of one.
/// </summary>
public sealed class VimSearchCountTests
{
    [Theory]
    [InlineData("foo", true)]
    [InlineData("foo", false)]
    [InlineData("^", true)]
    [InlineData("^", false)]
    [InlineData("o*", true)]
    [InlineData("o*", false)]
    [InlineData(".", true)]
    [InlineData(".", false)]
    [InlineData("nowhere", true)]
    [InlineData("nowhere", false)]
    public void ACount_LandsWhereThatManySearchesWould(string pattern, bool forward)
    {
        const string Text = "foo bar foo\nfoofoo 😀 baz\n\nfoo";
        Regex regex = new(pattern, RegexOptions.Multiline);
        int[] matches = [.. regex.Matches(Text).Select(match => match.Index).Where(at => (at == Text.Length) || !char.IsLowSurrogate(Text[at]))];

        for (int caret = 0; caret <= Text.Length; caret++)
        {
            VimSearchHit? expected = null;
            int at = caret;
            bool wrapped = false;

            for (int count = 1; count <= 70; count++)
            {
                if (matches.Length > 0)
                {
                    (at, bool round) = Step(matches, at, forward);
                    wrapped |= round;
                    expected = new VimSearchHit(at, wrapped);
                }

                Assert.Equal(expected, VimSearch.Find(new FakeVimBuffer(Text), regex, caret, forward, count));
            }
        }
    }

    [Theory]
    [InlineData("50n")]
    [InlineData("99999n")]
    [InlineData("99999N")]
    public void ACount_ReadsTheTextOnce(string keys)
    {
        string text = "|" + string.Concat(Enumerable.Repeat("a b\n", 200));
        int before = VimScript.Run(text, "/b<CR>").Buffer.WholeReads;

        Assert.Equal(before + 1, VimScript.Run(text, "/b<CR>" + keys).Buffer.WholeReads);
    }

    // One search, as vim takes it: the nearest match past the caret, or the first one from the other end.
    private static (int Offset, bool Wrapped) Step(IReadOnlyList<int> matches, int caret, bool forward)
    {
        IEnumerable<int> ahead = forward ? matches.Where(at => at > caret) : matches.Where(at => at < caret).Reverse();

        return ahead.Any() ? (ahead.First(), false) : (forward ? matches[0] : matches[^1], true);
    }
}
