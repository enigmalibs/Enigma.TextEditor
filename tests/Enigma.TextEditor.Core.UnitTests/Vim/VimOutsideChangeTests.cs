using Enigma.TextEditor.Core.Vim;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Vim;

/// <summary>
/// A character changed from outside the editor while an insert session is open — a task ticked in the Markdown preview:
/// an undo step of its own, that the session and <c>.</c> go on around.
/// </summary>
public sealed class VimOutsideChangeTests
{
    [Fact]
    public void InAnInsertSession_TheChangeIsAStepOfItsOwn()
    {
        VimRun run = VimScript.Run("[ ]\n|", "iab");

        Tick(run);
        Press(run, 'c');
        run.Engine.HandleKey(VimKey.Named(VimSpecialKey.Escape));
        Assert.Equal("[x]\nabc", run.Buffer.Text);
        Assert.Equal(0, run.Buffer.OpenUndoGroups);

        run.Engine.Undo();
        Assert.Equal("[x]\nab", run.Buffer.Text);
        run.Engine.Undo();
        Assert.Equal("[ ]\nab", run.Buffer.Text);
        run.Engine.Undo();
        Assert.Equal("[ ]\n", run.Buffer.Text);
    }

    [Theory]
    [InlineData("[ ]\n|", 1)]
    [InlineData("|\n[ ]", 4)]
    public void Dot_RepeatsAllThatWasTyped_AroundTheChange(string text, int mark)
    {
        VimRun run = VimScript.Run(text, "iab");

        // After the text typed so far when the task comes later.
        Tick(run, mark);
        Press(run, 'c');
        run.Engine.HandleKey(VimKey.Named(VimSpecialKey.Escape));
        run.Engine.HandleKey(VimKey.Typed('.'));

        Assert.Contains("ababcc", run.Buffer.Text, System.StringComparison.Ordinal);
    }

    [Fact]
    public void OutsideAnInsertSession_NoStepIsOpened()
    {
        VimRun run = VimScript.Run("|[ ]", "l");

        Tick(run);

        Assert.Equal(0, run.Buffer.UndoGroupsOpened);
        Assert.Equal(1, run.Buffer.UndoSteps);
        Assert.Equal(VimMode.Normal, run.Engine.Mode);
    }

    private static void Tick(VimRun run, int mark = 1)
    {
        run.Engine.BreakUndoStep();
        run.Buffer.Replace(mark, 1, "x");
        run.Engine.BreakUndoStep();
    }

    private static void Press(VimRun run, char character)
    {
        Assert.False(run.Engine.HandleKey(VimKey.Typed(character)));
        run.Buffer.Type(character);
    }
}
