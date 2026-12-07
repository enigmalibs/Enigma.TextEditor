using Enigma.TextEditor.Core.Vim;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Vim;

/// <summary>
/// <c>Ctrl+A</c> in the command modes: the whole buffer in linewise visual mode, as <c>ggVG</c> selects it, so that
/// the operator after it acts on all of it (BUG-E8C8).
/// </summary>
public sealed class VimSelectAllTests
{
    private const string ThreeLines = "abc\nd|ef\n  ghi";

    [Fact]
    public void CtrlA_InNormalMode_SelectsEveryLine_WithTheCaretOnTheLastLinesFirstNonBlank()
    {
        VimRun run = VimScript.Run(ThreeLines, "<C-a>");

        Assert.Equal(VimMode.VisualLine, run.Mode);
        Assert.Equal("[abc\ndef\n  |ghi]", run.Highlight);
    }

    [Fact]
    public void CtrlA_WithShift_IsTheSameKey()
    {
        VimRun run = VimScript.Run(ThreeLines, "<C-A>");

        Assert.Equal(VimMode.VisualLine, run.Mode);
        Assert.Equal("[abc\ndef\n  |ghi]", run.Highlight);
    }

    [Fact]
    public void CtrlA_ThenC_ChangesEverything_AndTypesInInsertMode()
    {
        VimRun changing = VimScript.Run(ThreeLines, "<C-a>c");

        Assert.Equal(VimMode.Insert, changing.Mode);
        Assert.Equal("|", changing.Text);

        VimRun typed = VimScript.Run(ThreeLines, "<C-a>cX<Esc>");

        Assert.Equal(VimMode.Normal, typed.Mode);
        Assert.Equal("|X", typed.Text);
        Assert.Equal(new VimRegister("abc\ndef\n  ghi", VimRegisterKind.Linewise), typed.Register);
    }

    [Fact]
    public void CtrlA_ThenD_DeletesEverything_IntoTheRegister_Linewise()
    {
        VimRun run = VimScript.Run(ThreeLines, "<C-a>d");

        Assert.Equal(VimMode.Normal, run.Mode);
        Assert.Equal("|", run.Text);
        Assert.Equal(new VimRegister("abc\ndef\n  ghi", VimRegisterKind.Linewise), run.Register);
    }

    [Fact]
    public void CtrlA_ThenY_YanksEverything_Linewise_AndChangesNothing()
    {
        VimRun run = VimScript.Run(ThreeLines, "<C-a>y");

        Assert.Equal(VimMode.Normal, run.Mode);
        Assert.Equal("abc\ndef\n  ghi", run.Buffer.Text);
        Assert.Null(run.Buffer.Selection);
        Assert.Equal(new VimRegister("abc\ndef\n  ghi", VimRegisterKind.Linewise), run.Register);
    }

    [Theory]
    [InlineData("vl")]
    [InlineData("V")]
    [InlineData("Vk")]
    public void CtrlA_InAVisualMode_SelectsEveryLineInstead(string keys)
    {
        VimRun run = VimScript.Run(ThreeLines, keys + "<C-a>");

        Assert.Equal(VimMode.VisualLine, run.Mode);
        Assert.Equal("[abc\ndef\n  |ghi]", run.Highlight);
    }

    [Theory]
    [InlineData("d")]
    [InlineData("3")]
    [InlineData("\"a")]
    [InlineData("g")]
    public void CtrlA_DropsWhatWasHalfTyped(string keys)
    {
        VimRun run = VimScript.Run(ThreeLines, keys + "<C-a>");

        Assert.Equal(VimMode.VisualLine, run.Mode);
        Assert.False(run.Engine.HasPendingSequence);
        Assert.Equal("abc\ndef\n  ghi", run.Buffer.Text);

        // The next key starts a command of its own: 'd' deletes the selection rather than finishing a 'dd'.
        VimRun deleted = VimScript.Run(ThreeLines, keys + "<C-a>d");

        Assert.Equal("|", deleted.Text);
    }

    [Fact]
    public void CtrlA_OnAnEmptyBuffer_SelectsItsOneLine_AndCStillEntersInsertMode()
    {
        VimRun selected = VimScript.Run("|", "<C-a>");

        Assert.Equal(VimMode.VisualLine, selected.Mode);

        VimRun changing = VimScript.Run("|", "<C-a>c");

        Assert.Equal(VimMode.Insert, changing.Mode);

        Assert.Equal("|X", VimScript.Run("|", "<C-a>cX<Esc>").Text);
    }

    [Fact]
    public void CtrlA_OnABufferEndingWithALineBreak_ChangesItAll()
    {
        VimRun run = VimScript.Run("a|bc\ndef\n", "<C-a>cX<Esc>");

        Assert.Equal("|X", run.Text);
    }

    [Fact]
    public void CtrlA_InInsertMode_IsTurnedDown_AndInsertModeStays()
    {
        VimRun run = VimScript.Run(ThreeLines, "i");

        Assert.False(run.Engine.HandleKey(VimKey.Typed('a', VimModifiers.Control)));
        Assert.Equal(VimMode.Insert, run.Engine.Mode);
        Assert.Null(run.Buffer.Selection);
    }

    [Fact]
    public void CtrlA_WithTheCommandLineOpen_IsTurnedDown_AndTheLineStaysOpen()
    {
        VimRun run = VimScript.Run(ThreeLines, ":s");

        Assert.False(run.Engine.HandleKey(VimKey.Typed('a', VimModifiers.Control)));
        Assert.Equal(VimMode.Normal, run.Engine.Mode);
        Assert.Equal(":s", run.CommandLine);
        Assert.Null(run.Buffer.Selection);
    }

    [Fact]
    public void Gv_AfterLeavingIt_SelectsEveryLineAgain()
    {
        VimRun run = VimScript.Run(ThreeLines, "<C-a><Esc>ggl");

        Assert.Equal(VimMode.Normal, run.Mode);

        run.Engine.HandleKey(VimKey.Typed('g'));
        run.Engine.HandleKey(VimKey.Typed('v'));

        Assert.Equal(VimMode.VisualLine, run.Engine.Mode);
        Assert.Equal("[abc\ndef\n  |ghi]", run.Highlight);
    }

    [Fact]
    public void ARecording_TakesCtrlADown_AndPlaysItBack()
    {
        VimRun run = VimScript.Run(ThreeLines, "qa<C-a>yq");

        Assert.Equal("<C-a>y", run.RegisterNamed('a')?.Text);

        // Played back after the text has changed, it selects all of what is there now.
        VimRun replayed = VimScript.Run("|one\ntwo", "qa<C-a>q<Esc>Gx@a");

        Assert.Equal(VimMode.VisualLine, replayed.Mode);
        Assert.Equal("[one\n|wo]", replayed.Highlight);
    }

    [Theory]
    [InlineData("")]
    [InlineData("vl")]
    [InlineData("Vk")]
    [InlineData("d")]
    [InlineData("<C-w>")]
    public void SelectAll_FromAMenu_SelectsEveryLine_LikeTheKey(string keys)
    {
        VimRun run = VimScript.Run(ThreeLines, keys);

        Assert.True(run.Engine.SelectAll());

        Assert.Equal(VimMode.VisualLine, run.Engine.Mode);
        Assert.False(run.Engine.HasPendingSequence);
        Assert.Equal("[abc\ndef\n  |ghi]", run.Highlight);
    }

    [Theory]
    [InlineData("i")]
    [InlineData(":s")]
    public void SelectAll_FromAMenu_IsTurnedDown_WhereTheKeyIs(string keys)
    {
        VimRun run = VimScript.Run(ThreeLines, keys);
        VimMode mode = run.Engine.Mode;

        Assert.False(run.Engine.SelectAll());

        Assert.Equal(mode, run.Engine.Mode);
        Assert.Null(run.Buffer.Selection);
    }

    [Fact]
    public void SelectAll_FromAMenu_ThenC_ChangesEverything()
    {
        VimRun run = VimScript.Run(ThreeLines, string.Empty);

        run.Engine.SelectAll();
        run.Engine.HandleKey(VimKey.Typed('c'));

        Assert.Equal(VimMode.Insert, run.Engine.Mode);
        Assert.Equal(string.Empty, run.Buffer.Text);
    }

    [Fact]
    public void SelectAll_FromAMenu_IsRecordedAsTheKey()
    {
        VimRun run = VimScript.Run(ThreeLines, "qa");

        run.Engine.SelectAll();
        run.Engine.HandleKey(VimKey.Typed('y'));
        run.Engine.HandleKey(VimKey.Typed('q'));

        Assert.Equal("<C-a>y", run.RegisterNamed('a')?.Text);
    }
}
