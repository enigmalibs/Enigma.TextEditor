using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Layout;
using Enigma.TextEditor.Core.Vim;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Xunit;
using AvaloniaTextEditor = AvaloniaEdit.TextEditor;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// What a view does when its file's new text goes in: it keeps its caret, its selection and its scroll, or keeps to the
/// end when that is where it was.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class DiskRefreshViewTests(HeadlessAvaloniaFixture fixture)
{
    private const int LineCount = 500;

    [Fact]
    public void ASelectionInTheMiddle_StaysWhereItIs_AndTheViewDoesNotMove()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            int start = editor.Document.GetLineByNumber(250).Offset;
            editor.Select(start, 40);
            ScrollTo(editor, editor.ExtentHeight / 2);
            double scrolled = editor.VerticalOffset;
            int caret = editor.CaretOffset;
            Assert.True(scrolled > 0);

            Append(document, Lines(LineCount + 1, 50));

            Assert.Equal((start, 40), (editor.SelectionStart, editor.SelectionLength));
            Assert.Equal(caret, editor.CaretOffset);
            Assert.Equal(scrolled, editor.VerticalOffset);
            window.Close();
        });

    [Fact]
    public void ASelectionThatReachesTheEnd_IsNotExtended_AndTheViewDoesNotMove()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            int start = editor.Document.TextLength - 30;
            GoToEnd(editor);
            editor.Select(start, 30);
            Dispatcher.UIThread.RunJobs();
            double scrolled = editor.VerticalOffset;
            int caret = editor.CaretOffset;

            Append(document, Lines(LineCount + 1, 50));

            Assert.Equal((start, 30), (editor.SelectionStart, editor.SelectionLength));
            Assert.Equal(caret, editor.CaretOffset);
            Assert.Equal(scrolled, editor.VerticalOffset);
            window.Close();
        });

    [Fact]
    public void ACaretAtTheEnd_WithTheEndOnScreen_FollowsTheText()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            GoToEnd(editor);

            // More than a screenful, then one line at a time, as a log grows.
            Append(document, Lines(LineCount + 1, 50));
            AssertIsAtTheEnd(editor);

            Append(document, "one more\n");
            Append(document, "and another\n");
            AssertIsAtTheEnd(editor);
            window.Close();
        });

    [Fact]
    public void ACaretAtTheEnd_WithTheViewScrolledAway_KeepsToTheEndWithoutScrolling_UntilTheEndIsBackOnScreen()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            GoToEnd(editor);
            ScrollTo(editor, 0);

            Append(document, Lines(LineCount + 1, 50));

            Assert.Equal(0, editor.VerticalOffset);
            Assert.Equal(editor.Document.TextLength, editor.CaretOffset);

            ScrollTo(editor, editor.TextArea.TextView.DocumentHeight - editor.ViewportHeight);
            Append(document, Lines(LineCount + 51, 50));
            AssertIsAtTheEnd(editor);
            window.Close();
        });

    [Fact]
    public void ScrolledPastTheEnd_TheTextFillsTheRoomBelowIt_BeforeTheViewMoves()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            GoToEnd(editor);

            // The last line at the top of the view: its end is on screen, with room below it.
            ScrollTo(editor, editor.ExtentHeight - editor.ViewportHeight);
            double scrolled = editor.VerticalOffset;

            Append(document, "one more\n");
            Assert.Equal(editor.Document.TextLength, editor.CaretOffset);
            Assert.Equal(scrolled, editor.VerticalOffset);

            Append(document, Lines(LineCount + 2, 50));
            AssertIsAtTheEnd(editor);
            window.Close();
        });

    [Fact]
    public void ACaretInTheMiddle_StaysThere_AndTheViewDoesNotMove()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            editor.CaretOffset = editor.Document.GetLineByNumber(250).Offset + 3;
            editor.TextArea.Caret.BringCaretToView();
            Dispatcher.UIThread.RunJobs();
            int caret = editor.CaretOffset;
            double scrolled = editor.VerticalOffset;
            Assert.True(scrolled > 0);

            Append(document, Lines(LineCount + 1, 50));

            Assert.Equal(caret, editor.CaretOffset);
            Assert.Equal(scrolled, editor.VerticalOffset);
            window.Close();
        });

    [Fact]
    public void ACaretInTheMiddle_WithTheEndOnScreen_DoesNotFollow()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            editor.CaretOffset = editor.Document.GetLineByNumber(LineCount - 2).Offset;
            ScrollTo(editor, editor.TextArea.TextView.DocumentHeight - editor.ViewportHeight);
            int caret = editor.CaretOffset;
            double scrolled = editor.VerticalOffset;

            Append(document, Lines(LineCount + 1, 50));

            Assert.Equal(caret, editor.CaretOffset);
            Assert.Equal(scrolled, editor.VerticalOffset);
            window.Close();
        });

    [Fact]
    public void ATabLeftAtTheEnd_ComesBackAtTheEnd_WhenItsTextGrewMeanwhile()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            EditorTabViewModel left = harness.Workspace.ActiveTab!;
            GoToEnd(editor);
            await harness.Workspace.OpenAsync(harness.Folder.Write("other.txt", "other\n"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("other\n", editor.Document.Text);

            Append(document, Lines(LineCount + 1, 50));
            Assert.Equal(0, editor.CaretOffset);

            harness.Workspace.ActivePane.ActiveTab = left;
            Dispatcher.UIThread.RunJobs();

            AssertIsAtTheEnd(editor);
            window.Close();
        });

    [Fact]
    public void ATabLeftInTheMiddle_ComesBackThere_WhenItsTextGrewMeanwhile()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            EditorTabViewModel left = harness.Workspace.ActiveTab!;
            editor.CaretOffset = editor.Document.GetLineByNumber(250).Offset;
            int caret = editor.CaretOffset;
            await harness.Workspace.OpenAsync(harness.Folder.Write("other.txt", "other\n"));
            Dispatcher.UIThread.RunJobs();

            Append(document, Lines(LineCount + 1, 50));
            harness.Workspace.ActivePane.ActiveTab = left;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(caret, editor.CaretOffset);
            window.Close();
        });

    [Fact]
    public void TwoPanesOnOneBuffer_EachDecideForThemselves()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor atTheEnd) = await ShowLinesAsync(harness);
            EditorPaneViewModel other = harness.Workspace.Split(SplitAxis.Columns);
            await harness.Workspace.OpenAsync(document.FilePath!);
            Dispatcher.UIThread.RunJobs();
            AvaloniaTextEditor inTheMiddle = window.GetVisualDescendants().OfType<EditorPaneView>()
                .Single(pane => ReferenceEquals(pane.DataContext, other)).EditorControl;
            Assert.NotSame(atTheEnd, inTheMiddle);
            Assert.Same(atTheEnd.Document, inTheMiddle.Document);

            GoToEnd(atTheEnd);
            inTheMiddle.CaretOffset = inTheMiddle.Document.GetLineByNumber(250).Offset;
            ScrollTo(inTheMiddle, inTheMiddle.ExtentHeight / 2);
            int caret = inTheMiddle.CaretOffset;
            double scrolled = inTheMiddle.VerticalOffset;

            Append(document, Lines(LineCount + 1, 50));

            AssertIsAtTheEnd(atTheEnd);
            Assert.Equal(caret, inTheMiddle.CaretOffset);
            Assert.Equal(scrolled, inTheMiddle.VerticalOffset);
            window.Close();
        });

    [Fact]
    public void AVisualSelection_StaysThroughAnAppend_AndItsOperatorActsOnIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            editor.CaretOffset = editor.Document.GetLineByNumber(250).Offset;
            Type(window, "vjl");
            (int Start, int Length) selected = (editor.SelectionStart, editor.SelectionLength);
            Assert.True(selected.Length > 0);

            Append(document, Lines(LineCount + 1, 50));

            Assert.Equal(VimMode.Visual, Mode(window));
            Assert.Equal(selected, (editor.SelectionStart, editor.SelectionLength));

            int length = editor.Document.TextLength;
            Type(window, "d");
            Assert.Equal(length - selected.Length, editor.Document.TextLength);
            window.Close();
        });

    [Theory]
    [InlineData("v", VimMode.Visual)]
    [InlineData("V", VimMode.VisualLine)]
    public void AVisualSelectionStartedOnTheEmptyLastLine_IsNotStretchedByAnAppend(string key, VimMode mode)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            Type(window, "G" + key);
            int caret = editor.CaretOffset;
            double scrolled = editor.VerticalOffset;
            Assert.Equal(editor.Document.TextLength, caret);

            Append(document, Lines(LineCount + 1, 50));

            Assert.Equal(mode, Mode(window));
            Assert.Equal(caret, editor.CaretOffset);
            Assert.Equal(scrolled, editor.VerticalOffset);
            window.Close();
        });

    [Fact]
    public void AVisualSelection_EndsWhenTheTextBeforeItChanges()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            editor.CaretOffset = editor.Document.GetLineByNumber(250).Offset;
            Type(window, "vjl");

            Refresh(document, "a line put first\n" + document.Document.Text);

            Assert.Equal(VimMode.Normal, Mode(window));
            Assert.Equal(0, editor.SelectionLength);
            window.Close();
        });

    [Fact]
    public void AVisualSelection_EndsWhenItsTextIsGone()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            editor.CaretOffset = editor.Document.GetLineByNumber(250).Offset;
            Type(window, "Vjj");

            Refresh(document, string.Empty);

            Assert.Equal(VimMode.Normal, Mode(window));
            Assert.Equal((0, 0), (editor.CaretOffset, editor.SelectionLength));
            window.Close();
        });

    [Fact]
    public void AnInsertSession_EndsInNormalMode_AndUndoStillWorksAfterIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            Type(window, "i");
            Assert.Equal(VimMode.Insert, Mode(window));

            Append(document, "one more\n");

            Assert.Equal(VimMode.Normal, Mode(window));
            string grown = editor.Document.Text;
            Assert.EndsWith("one more\n", grown, StringComparison.Ordinal);

            Type(window, "ix");
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("x" + grown, editor.Document.Text);

            Type(window, "u");
            Assert.Equal(grown, editor.Document.Text);
            Assert.False(document.IsDirty);
            window.Close();
        });

    [Fact]
    public void WithVimOn_G_FollowsTheEnd_OfAFileWithNoFinalLineBreak()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowAsync(harness, Lines(1, LineCount).TrimEnd('\n'));
            Type(window, "G");

            // On the last character each time: normal mode has no place after it.
            Append(document, "\n" + Lines(LineCount + 1, 50).TrimEnd('\n'));
            Assert.Equal(editor.Document.TextLength - 1, editor.CaretOffset);
            AssertShowsTheEnd(editor);

            Append(document, "\none more");
            Assert.Equal(editor.Document.TextLength - 1, editor.CaretOffset);
            AssertShowsTheEnd(editor);
            window.Close();
        });

    [Fact]
    public void WithVimOn_AnAppendBelowTheCaret_LeavesTheColumnItsMotionsKeepTo()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowAsync(harness, "a long line\nab\na long line\nlast\n");
            Type(window, "7lj");
            Assert.Equal((2, 2), (editor.TextArea.Caret.Line, editor.TextArea.Caret.Column));

            Append(document, "one more\n");
            Type(window, "j");

            Assert.Equal((3, 8), (editor.TextArea.Caret.Line, editor.TextArea.Caret.Column));
            window.Close();
        });

    [Fact]
    public void AFileWrittenOnDisk_IsShownAsItIs_AndFollowedToItsEnd()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = WithoutVim();
            (MainWindow window, DocumentViewModel document, AvaloniaTextEditor editor) = await ShowLinesAsync(harness);
            GoToEnd(editor);

            File.AppendAllText(document.FilePath!, Lines(LineCount + 1, 50));
            await harness.DiskChanges.CheckNowAsync();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Lines(1, LineCount + 50), editor.Document.Text);
            AssertIsAtTheEnd(editor);
            window.Close();
        });

    private static EditorHarness WithoutVim() => new(settings => settings.VimEnabled = false);

    // Numbered lines, each ending with a line break.
    private static string Lines(int from, int count)
        => string.Concat(Enumerable.Range(from, count).Select(number => $"line {number} of the log\n"));

    private static Task<(MainWindow Window, DocumentViewModel Document, AvaloniaTextEditor Editor)> ShowLinesAsync(EditorHarness harness)
        => ShowAsync(harness, Lines(1, LineCount));

    private static async Task<(MainWindow Window, DocumentViewModel Document, AvaloniaTextEditor Editor)> ShowAsync(EditorHarness harness, string text)
    {
        EditorTabViewModel tab = (await harness.Workspace.OpenAsync(harness.Folder.Write("app.log", text)))!;
        MainWindow window = new() { DataContext = harness.Window };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        EditorPaneView pane = window.GetVisualDescendants().OfType<EditorPaneView>().Single();
        pane.FocusEditor();
        Dispatcher.UIThread.RunJobs();

        return (window, tab.Document, pane.EditorControl);
    }

    private static void Append(DocumentViewModel document, string text) => Refresh(document, document.Document.Text + text);

    // What the application does with a file read again.
    private static void Refresh(DocumentViewModel document, string after)
    {
        document.ApplyDiskChange(new DocumentContent(after, document.Format), TextSplice.Between(document.Document.Text, after));
        Dispatcher.UIThread.RunJobs();
    }

    private static void GoToEnd(AvaloniaTextEditor editor)
    {
        editor.CaretOffset = editor.Document.TextLength;
        editor.TextArea.Caret.BringCaretToView();
        Dispatcher.UIThread.RunJobs();
        AssertIsAtTheEnd(editor);
    }

    // As the wheel or the minimap scrolls: the view alone, the caret left where it is.
    private static void ScrollTo(AvaloniaTextEditor editor, double offset)
    {
        ScrollViewer scroll = editor.GetVisualDescendants().OfType<ScrollViewer>().First(viewer => viewer.Name == "PART_ScrollViewer");
        scroll.Offset = new Vector(0, offset);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(offset, editor.VerticalOffset, 3);
    }

    private static void AssertIsAtTheEnd(AvaloniaTextEditor editor)
    {
        Assert.Equal(editor.Document.TextLength, editor.CaretOffset);
        AssertShowsTheEnd(editor);
    }

    // The last line at the bottom of the view, down to the caret's bottom: a few pixels above the line's own when there is
    // text on it. The scroll extent is no measure of it: it goes on past the end.
    private static void AssertShowsTheEnd(AvaloniaTextEditor editor)
    {
        double end = editor.TextArea.TextView.DocumentHeight;

        Assert.True(editor.VerticalOffset > 0);
        Assert.InRange(editor.VerticalOffset + editor.ViewportHeight, end - 5, end + 0.01);
    }

    private static void Type(MainWindow window, string keys)
    {
        foreach (char key in keys)
        {
            window.KeyTextInput(key.ToString());
        }

        Dispatcher.UIThread.RunJobs();
    }

    private static VimMode? Mode(MainWindow window)
        => window.GetVisualDescendants().OfType<EditorPaneView>().Single().Vim?.Mode;
}
