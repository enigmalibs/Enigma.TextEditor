using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Rendering;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// Clicks on the text with vim on, through the real window (BUG-47C2).
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class VimPointerViewTests(HeadlessAvaloniaFixture fixture)
{
    private const string Text = "abc\ndefgh\n";

    private const string Words = "foo bar baz\n";

    [Fact]
    public void AClickPastTheEndOfALine_InNormalMode_PutsTheBlockOnItsLastCharacter()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);

            Click(window, PastTheEndOf(window, line: 1));

            Assert.Equal(2, Editor(window).CaretOffset);
            Assert.Equal("NORMAL", ModeText(window));

            window.KeyTextInput("x");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("ab\ndefgh\n", Editor(window).Document.Text);
            window.Close();
        });

    [Fact]
    public void AClickPastTheEndOfALine_InInsertMode_LeavesTheCaretAfterIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);
            window.KeyTextInput("i");

            Click(window, PastTheEndOf(window, line: 1));

            Assert.Equal(3, Editor(window).CaretOffset);
            Assert.Equal("INSERT", ModeText(window));
            window.Close();
        });

    [Fact]
    public void AClick_EndsAVisualMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);
            window.KeyTextInput("vl");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("VISUAL", ModeText(window));

            Click(window, PastTheEndOf(window, line: 2));

            Assert.Equal("NORMAL", ModeText(window));
            Assert.True(Editor(window).TextArea.Selection.IsEmpty);
            Assert.Equal(8, Editor(window).CaretOffset);
            window.Close();
        });

    [Fact]
    public void WithVimOff_AClickPastTheEndOfALine_LeavesTheCaretAfterIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.VimEnabled = false);
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);

            Click(window, PastTheEndOf(window, line: 1));

            Assert.Equal(3, Editor(window).CaretOffset);
            window.Close();
        });

    [Fact]
    public void ADoubleClickOnAWord_InNormalMode_SelectsItInVisualMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Words));
            MainWindow window = Show(harness);

            DoubleClick(window, On(window, line: 1, column: 6));

            Assert.Equal("VISUAL", ModeText(window));
            Assert.Equal("bar", Editor(window).SelectedText);
            Assert.Equal(6, Editor(window).CaretOffset);

            window.KeyTextInput("d");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("foo  baz\n", Editor(window).Document.Text);
            Assert.Equal("NORMAL", ModeText(window));
            window.Close();
        });

    [Fact]
    public void AfterADoubleClick_EscAndAClickBothEndVisualMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Words));
            MainWindow window = Show(harness);

            DoubleClick(window, On(window, line: 1, column: 6));
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("NORMAL", ModeText(window));
            Assert.True(Editor(window).TextArea.Selection.IsEmpty);

            DoubleClick(window, On(window, line: 1, column: 10));
            Assert.Equal("VISUAL", ModeText(window));
            Assert.Equal("baz", Editor(window).SelectedText);

            // Eight characters from the double-click: outside the rectangle a second click must land in, so the platform
            // counts a fresh single click however soon it comes.
            Click(window, On(window, line: 1, column: 2));
            Assert.Equal("NORMAL", ModeText(window));
            Assert.True(Editor(window).TextArea.Selection.IsEmpty);
            Assert.Equal("foo bar baz\n", Editor(window).Document.Text);
            window.Close();
        });

    [Fact]
    public void ADoubleClick_InInsertMode_SelectsTheWord_AndStaysInInsertMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Words));
            MainWindow window = Show(harness);
            window.KeyTextInput("i");

            DoubleClick(window, On(window, line: 1, column: 6));

            Assert.Equal("INSERT", ModeText(window));
            Assert.Equal("bar", Editor(window).SelectedText);
            window.Close();
        });

    [Fact]
    public void ATripleClick_SelectsTheLine_InLinewiseVisualMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Words));
            MainWindow window = Show(harness);
            Point point = On(window, line: 1, column: 6);

            DoubleClick(window, point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("V-LINE", ModeText(window));

            window.KeyTextInput("d");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("", Editor(window).Document.Text);
            window.Close();
        });

    [Fact]
    public void WithVimOff_ADoubleClickSelectsTheWord()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.VimEnabled = false);
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Words));
            MainWindow window = Show(harness);

            DoubleClick(window, On(window, line: 1, column: 6));

            Assert.Equal("bar", Editor(window).SelectedText);
            Assert.Equal(7, Editor(window).CaretOffset);
            window.Close();
        });

    [Fact]
    public void ADrag_InNormalMode_SelectsTheTextInVisualMode_ForTheNextOperator()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Words));
            MainWindow window = Show(harness);

            // From just before 'b' to just before 'z': the editor selects "bar ba".
            Drag(window, Before(window, line: 1, column: 5), Before(window, line: 1, column: 11));

            Assert.Equal("VISUAL", ModeText(window));
            Assert.Equal("bar ba", Editor(window).SelectedText);
            Assert.Equal(9, Editor(window).CaretOffset);

            window.KeyTextInput("d");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("foo z\n", Editor(window).Document.Text);
            Assert.Equal("NORMAL", ModeText(window));
            window.Close();
        });

    [Fact]
    public void ADragBackwards_PutsTheCaretOnTheFirstCharacter()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Words));
            MainWindow window = Show(harness);

            Drag(window, Before(window, line: 1, column: 11), Before(window, line: 1, column: 5));

            Assert.Equal("VISUAL", ModeText(window));
            Assert.Equal("bar ba", Editor(window).SelectedText);
            Assert.Equal(4, Editor(window).CaretOffset);

            window.KeyTextInput("y");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("NORMAL", ModeText(window));
            Assert.Equal("bar ba", harness.VimShared.Registers.Get('"')?.Text);
            window.Close();
        });

    [Fact]
    public void AShiftClick_InNormalMode_SelectsFromTheCaretInVisualMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Words));
            MainWindow window = Show(harness);
            Click(window, Before(window, line: 1, column: 1));

            Point to = Before(window, line: 1, column: 7);
            window.MouseDown(to, MouseButton.Left, RawInputModifiers.Shift);
            window.MouseUp(to, MouseButton.Left, RawInputModifiers.Shift);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("VISUAL", ModeText(window));
            Assert.Equal("foo ba", Editor(window).SelectedText);
            Assert.Equal(5, Editor(window).CaretOffset);
            window.Close();
        });

    [Fact]
    public void ADrag_InLinewiseVisualMode_ReplacesTheSelection_Charwise()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);
            window.KeyTextInput("V");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("V-LINE", ModeText(window));

            Drag(window, Before(window, line: 2, column: 2), Before(window, line: 2, column: 5));

            Assert.Equal("VISUAL", ModeText(window));
            Assert.Equal("efg", Editor(window).SelectedText);

            window.KeyTextInput("d");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("abc\ndh\n", Editor(window).Document.Text);
            window.Close();
        });

    [Fact]
    public void AClickOnALineNumber_SelectsThatLine_InLinewiseVisualMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "one\ntwo\nthree\n"));
            MainWindow window = Show(harness);

            Click(window, OnLineNumber(window, line: 2));

            Assert.Equal("V-LINE", ModeText(window));

            window.KeyTextInput("d");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("one\nthree\n", Editor(window).Document.Text);
            window.Close();
        });

    [Fact]
    public void ADragOverTheLineNumbers_SelectsThoseLines_InLinewiseVisualMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "one\ntwo\nthree\nfour\n"));
            MainWindow window = Show(harness);

            Drag(window, OnLineNumber(window, line: 1), OnLineNumber(window, line: 3));

            Assert.Equal("V-LINE", ModeText(window));

            window.KeyTextInput("d");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("four\n", Editor(window).Document.Text);
            window.Close();
        });

    [Fact]
    public void AnAltDrag_LeavesItsBlockToTheEditor_InNormalMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "abcd\nefgh\nijkl\n"));
            MainWindow window = Show(harness);
            Point from = Before(window, line: 1, column: 2);
            Point to = Before(window, line: 3, column: 4);

            window.MouseDown(from, MouseButton.Left, RawInputModifiers.Alt);
            window.MouseMove(to, RawInputModifiers.LeftMouseButton | RawInputModifiers.Alt);
            window.MouseUp(to, MouseButton.Left, RawInputModifiers.Alt);
            Dispatcher.UIThread.RunJobs();

            Assert.IsType<RectangleSelection>(Editor(window).TextArea.Selection);
            Assert.Equal("NORMAL", ModeText(window));
            window.Close();
        });

    [Fact]
    public void ADrag_InInsertMode_StaysInInsertMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Words));
            MainWindow window = Show(harness);
            window.KeyTextInput("i");

            Drag(window, Before(window, line: 1, column: 5), Before(window, line: 1, column: 11));

            Assert.Equal("INSERT", ModeText(window));
            Assert.Equal("bar ba", Editor(window).SelectedText);
            window.Close();
        });

    [Fact]
    public void WithVimOff_ADragSelects_AsTheEditorAlwaysDid()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.VimEnabled = false);
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Words));
            MainWindow window = Show(harness);

            Drag(window, Before(window, line: 1, column: 5), Before(window, line: 1, column: 11));

            Assert.Equal("bar ba", Editor(window).SelectedText);
            Assert.Equal(10, Editor(window).CaretOffset);
            window.Close();
        });

    /// <summary>
    /// A point on a line's number, in the window's coordinates: on its last digit, drawn against the margin's right
    /// edge — the margin has no background, and only what it draws takes the pointer.
    /// </summary>
    internal static Point OnLineNumber(MainWindow window, int line)
    {
        AvaloniaEdit.TextEditor editor = Editor(window);
        TextView view = editor.TextArea.TextView;
        view.EnsureVisualLines();
        LineNumberMargin margin = editor.TextArea.LeftMargins.OfType<LineNumberMargin>().Single();

        double y = view.GetVisualPosition(new TextViewPosition(line, 1), VisualYPosition.LineMiddle).Y - view.ScrollOffset.Y;

        return margin.TranslatePoint(new Point(margin.Bounds.Width - 3, y), window)!.Value;
    }

    /// <summary>
    /// A point just inside a character's left edge — where the editor puts the caret before it — in the window's
    /// coordinates.
    /// </summary>
    internal static Point Before(MainWindow window, int line, int column)
    {
        TextView view = Editor(window).TextArea.TextView;
        view.EnsureVisualLines();

        Point edge = view.GetVisualPosition(new TextViewPosition(line, column), VisualYPosition.LineMiddle) - view.ScrollOffset;

        return view.TranslatePoint(edge + new Point(1, 0), window)!.Value;
    }

    // The moves carry the held button, as a real drag's do: the line numbers only extend a selection while it is down.
    internal static void Drag(MainWindow window, Point from, Point to)
    {
        window.MouseDown(from, MouseButton.Left);
        window.MouseMove(new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2), RawInputModifiers.LeftMouseButton);
        window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        window.MouseUp(to, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>
    /// A point on a line, well to the right of its last character, in the window's coordinates.
    /// </summary>
    internal static Point PastTheEndOf(MainWindow window, int line)
    {
        AvaloniaEdit.TextEditor editor = Editor(window);
        TextView view = editor.TextArea.TextView;
        view.EnsureVisualLines();

        int length = editor.Document.GetLineByNumber(line).Length;
        Point end = view.GetVisualPosition(new TextViewPosition(line, length + 1), VisualYPosition.LineMiddle) - view.ScrollOffset;

        return view.TranslatePoint(end + new Point(40, 0), window)!.Value;
    }

    /// <summary>
    /// A point in the middle of a character, in the window's coordinates.
    /// </summary>
    internal static Point On(MainWindow window, int line, int column)
    {
        TextView view = Editor(window).TextArea.TextView;
        view.EnsureVisualLines();

        Point left = view.GetVisualPosition(new TextViewPosition(line, column), VisualYPosition.LineMiddle) - view.ScrollOffset;
        Point right = view.GetVisualPosition(new TextViewPosition(line, column + 1), VisualYPosition.LineMiddle) - view.ScrollOffset;

        return view.TranslatePoint(new Point((left.X + right.X) / 2, left.Y), window)!.Value;
    }

    internal static void Click(MainWindow window, Point point)
    {
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    internal static void DoubleClick(MainWindow window, Point point)
    {
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    internal static string? ModeText(MainWindow window) => window.FindControl<TextBlock>("ModeText")?.Text;

    internal static AvaloniaEdit.TextEditor Editor(MainWindow window)
        => window.GetVisualDescendants().OfType<EditorPaneView>().Single().EditorControl;

    internal static MainWindow Show(EditorHarness harness)
    {
        MainWindow window = new() { DataContext = harness.Window };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.GetVisualDescendants().OfType<EditorPaneView>().Single().FocusEditor();
        Dispatcher.UIThread.RunJobs();

        return window;
    }
}
