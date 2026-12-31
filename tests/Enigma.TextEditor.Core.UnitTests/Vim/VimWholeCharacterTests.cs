using Enigma.TextEditor.Core.Vim;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Vim;

/// <summary>
/// Characters that take two UTF-16 units — an emoji — are one character to every command: none stops between the halves,
/// and none leaves half of one behind, which no encoding could write.
/// </summary>
public sealed class VimWholeCharacterTests
{
    [Theory]
    [InlineData("|😀ab", "l", "😀|ab")]
    [InlineData("|😀😁b", "2l", "😀😁|b")]
    [InlineData("a😀|b", "h", "a|😀b")]
    [InlineData("a😀😁|b", "2h", "a|😀😁b")]
    [InlineData("|a😀", "$", "a|😀")]
    [InlineData("|a😀", "9l", "a|😀")]
    [InlineData("a😀|b", "<BS>", "a|😀b")]
    [InlineData("|a😀b", "3|", "a|😀b")]
    [InlineData("ab|c\nx😀", "j", "abc\nx|😀")]
    [InlineData("|😀 😁 a", "e", "😀 |😁 a")]
    [InlineData("|😀 😁 a", "ee", "😀 😁 |a")]
    [InlineData("|a 😀😁 b", "e", "a 😀|😁 b")]
    [InlineData("|a 😀😁 b", "ee", "a 😀😁 |b")]
    [InlineData("|a 😀 b", "w", "a |😀 b")]
    public void AMotion_CountsItOnce_AndStopsOnIt(string before, string keys, string after)
        => Assert.Equal(after, VimScript.Run(before, keys).Text);

    [Theory]
    [InlineData("|😀ab", "x", "|ab")]
    [InlineData("|😀😁b", "2x", "|b")]
    [InlineData("a|😀", "x", "|a")]
    [InlineData("a😀|b", "X", "a|b")]
    [InlineData("|😀ab", "dl", "|ab")]
    [InlineData("a😀|b", "dh", "a|b")]
    [InlineData("|😀 b", "de", "|")]
    [InlineData("a|b😀c", "dt😀", "a|😀c")]
    [InlineData("a|b😀c", "df😀", "a|c")]
    [InlineData("a|😀", "d<Space>", "|a")]
    [InlineData("a|😀b", "d<Space>", "a|b")]
    [InlineData("|😀ab", "rb", "|bab")]
    [InlineData("|abc", "r😀", "|😀bc")]
    [InlineData("|😀😁c", "2rx", "x|xc")]
    [InlineData("|😀b", "3rx", "|😀b")]
    [InlineData("|😀ab", "~", "😀|ab")]
    [InlineData("|😀ab", "3~", "😀A|B")]
    [InlineData("|😀ab", "sx<Esc>", "|xab")]
    [InlineData("a|😀", "ix<Esc>", "a|x😀")]
    [InlineData("a|😀b", "ax<Esc>", "a😀|xb")]
    [InlineData("|a😀", "A<Esc>", "a|😀")]
    public void AChange_TakesItWhole(string before, string keys, string after)
        => Assert.Equal(after, VimScript.Run(before, keys).Text);

    [Theory]
    [InlineData("|😀ab", "vd", "|ab")]
    [InlineData("a|b😀c", "vld", "a|c")]
    [InlineData("a😀|bc", "vhd", "a|c")]
    [InlineData("|😀b\nc", "vjrx", "|xx\nx")]
    [InlineData("|a😀b", "v$r😁", "|😁😁😁")]
    [InlineData("|abc😀de", "vldw.", "c|e")]
    [InlineData("a|😀 b", "viwd", "a| b")]
    public void AVisualCommand_TakesItWhole(string before, string keys, string after)
        => Assert.Equal(after, VimScript.Run(before, keys).Text);

    [Theory]
    [InlineData("|a😀b😁c", "f😁", "a😀b|😁c")]
    [InlineData("|a😀b😁c", "t😁", "a😀|b😁c")]
    [InlineData("a😀b😁|c", "F😀", "a|😀b😁c")]
    [InlineData("a😀b😁|c", "T😀", "a😀|b😁c")]
    [InlineData("|a😀b😀c", "f😀;", "a😀b|😀c")]
    [InlineData("|a😀b😀c", "t😀;", "a😀|b😀c")]
    [InlineData("|a😀b", "t😁", "|a😀b")]
    public void AFind_LooksForBothHalves(string before, string keys, string after)
        => Assert.Equal(after, VimScript.Run(before, keys).Text);

    [Theory]
    [InlineData("|😀a", "yl$p", "😀a|😀")]
    [InlineData("|😀a", "ylP", "|😀😀a")]
    [InlineData("|😀a", "p", "|😀a")]
    [InlineData("a|😀", "yl2p", "a😀😀|😀")]
    [InlineData("|😀a", "xp", "a|😀")]
    public void APut_GoesAfterIt_AndLeavesTheCaretOnTheLastOne(string before, string keys, string after)
        => Assert.Equal(after, VimScript.Run(before, keys).Text);

    [Theory]
    [InlineData("|😀a", ":s/./x/<CR>", "|xa")]
    [InlineData("|😀a", ":s/./x/g<CR>", "|xx")]
    [InlineData("|😀a", ":s/./[$0]/<CR>", "|[😀]a")]
    [InlineData("|😀a", ":s/$/!/<CR>", "|😀a!")]
    [InlineData("|😀", ":s/z*/-/g<CR>", "|-😀-")]
    [InlineData("|a😀", ":s/a/😁/<CR>", "|😁😀")]
    public void ASubstitute_NeverTakesHalf(string before, string keys, string after)
        => Assert.Equal(after, VimScript.Run(before, keys).Text);

    [Theory]
    [InlineData("|a😀b", "/.<CR>", "a|😀b")]
    [InlineData("|a😀b", "/.<CR>n", "a😀|b")]
    [InlineData("a😀|b", "?.<CR>", "a|😀b")]
    public void ASearch_StopsOnceOnIt(string before, string keys, string after)
        => Assert.Equal(after, VimScript.Run(before, keys).Text);

    [Fact]
    public void BackspaceOnACommandLine_RubsItOutWhole()
        => Assert.Equal("|xb", VimScript.Run("|ab", ":s/a/x😀<BS>/<CR>").Text);

    [Fact]
    public void ARepeatedInsert_AfterItWasRubbedOut_TypesWhatWasLeft()
        => Assert.Equal("|aaX", VimScript.Run("|X", "ia😀<BS><Esc>.").Text);

    [Fact]
    public void HalfACharacterAfterR_IsNotAnArgument()
    {
        KeySequenceParser parser = new();

        Assert.Equal(VimParseStatus.Pending, parser.Feed(VimKey.Typed('r')).Status);
        Assert.Equal(VimParseStatus.Pending, parser.Feed(VimKey.Typed('\ud83d')).Status);
        Assert.NotEqual(VimParseStatus.Complete, parser.Feed(VimKey.Typed('x')).Status);
        Assert.False(parser.HasPendingSequence);
    }
}
