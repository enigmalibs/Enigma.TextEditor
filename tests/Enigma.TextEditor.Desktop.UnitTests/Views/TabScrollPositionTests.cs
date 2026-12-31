using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Xunit;
using AvaloniaTextEditor = AvaloniaEdit.TextEditor;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// Where a tab was scrolled to, in the real window: still there after another tab was shown, and after a restart.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class TabScrollPositionTests(HeadlessAvaloniaFixture fixture)
{
    private static readonly Vector Place = new(40, 2000);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ATabShownAgain_IsWhereItWasLeft(bool wordWrap)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.WordWrap = wordWrap);
            EditorTabViewModel a = await OpenAsync(harness, "a.txt", LongText);
            EditorTabViewModel b = await OpenAsync(harness, "b.txt", "short\n");
            MainWindow window = Show(harness);
            Activate(harness, a);
            double x = ScrollTo(window, wordWrap ? Place.WithX(0) : Place).X;

            if (wordWrap)
            {
                // Part-way down a line that takes several rows: line 63 is a long one.
                AvaloniaEdit.Rendering.TextView view = Pane(window).EditorControl.TextArea.TextView;
                ScrollTo(window, new Vector(0, view.GetVisualTopByDocumentLine(63) + (2.5 * view.DefaultLineHeight)));
                Assert.Equal(63, Top(window).Line);
            }

            (int Line, double Into) place = Top(window);

            Activate(harness, b);
            Assert.Equal(default, Scroller(window).Offset);

            Activate(harness, a);

            Assert.Equal(place, Top(window));
            Assert.Equal(x, Scroller(window).Offset.X);
            Assert.Equal(place, (a.TopLine, Math.Round(a.TopLineOffset, 3)));
            window.Close();
        });

    [Fact]
    public void ATabPassedOnTheWay_KeepsItsPlace()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.WordWrap = false);
            EditorTabViewModel a = await OpenAsync(harness, "a.txt", LongText);
            EditorTabViewModel b = await OpenAsync(harness, "b.txt", "short\n");
            MainWindow window = Show(harness);
            Activate(harness, a);
            ScrollTo(window, Place);
            Activate(harness, b);

            // Back and away again before the view could be put where it was, laid out in between.
            harness.Workspace.ActivePane.ActiveTab = a;
            window.UpdateLayout();
            harness.Workspace.ActivePane.ActiveTab = b;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            Activate(harness, a);

            Assert.Equal(Place, Scroller(window).Offset);
            window.Close();
        });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AfterARestart_ATabIsWhereItWasLeft(bool wordWrap)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness before = new(settings => settings.WordWrap = wordWrap);
            await OpenAsync(before, "a.txt", LongText);
            await before.Window.StartAsync(new StartupFiles([], []));
            MainWindow window = Show(before);
            ScrollTo(window, Place.WithX(0));
            (int Line, double Into) place = Top(window);
            window.Close();
            Dispatcher.UIThread.RunJobs();
            before.Session.Dispose();

            using EditorHarness after = new(settings => settings.WordWrap = wordWrap, sessionFolder: before.Folder.Root);
            window = Show(after);
            await after.Window.StartAsync(new StartupFiles([], []));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(place, Top(window));
            window.Close();
        });

    [Fact]
    public void ATabLeftAtTheEndOfItsFile_GoesOnFollowingIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.WordWrap = false);
            EditorTabViewModel a = await OpenAsync(harness, "a.log", LongText);
            EditorTabViewModel b = await OpenAsync(harness, "b.txt", "short\n");
            MainWindow window = Show(harness);
            Activate(harness, a);
            AvaloniaTextEditor editor = Pane(window).EditorControl;
            editor.CaretOffset = editor.Document.TextLength;
            editor.TextArea.Caret.BringCaretToView();
            Dispatcher.UIThread.RunJobs();
            double end = Scroller(window).Offset.Y;
            Assert.True(end > 0);

            Activate(harness, b);
            Activate(harness, a);
            Assert.Equal(end, Scroller(window).Offset.Y);

            File.AppendAllText(a.Document.FilePath!, "one more\nand another\n");
            await harness.DiskChanges.CheckNowAsync();
            Dispatcher.UIThread.RunJobs();

            Assert.True(Scroller(window).Offset.Y > end);
            window.Close();
        });

    private static string LongText
        => string.Concat(Enumerable.Range(1, 500).Select(number => $"line {number} {new string('x', number % 7 == 0 ? 400 : 20)}\n"));

    private static async Task<EditorTabViewModel> OpenAsync(EditorHarness harness, string name, string text)
    {
        await harness.Workspace.OpenAsync(harness.Folder.Write(name, text));

        return harness.Workspace.ActivePane.ActiveTab!;
    }

    private static void Activate(EditorHarness harness, EditorTabViewModel tab)
    {
        harness.Workspace.ActivePane.ActiveTab = tab;
        Dispatcher.UIThread.RunJobs();
    }

    private static Vector ScrollTo(MainWindow window, Vector place)
    {
        // Down to it a screen at a time, as a reader gets there: every line above has been laid out, wrapped or not.
        for (double y = 0; y < place.Y; y += 400)
        {
            Scroller(window).Offset = place.WithY(y);
            Dispatcher.UIThread.RunJobs();
        }

        Scroller(window).Offset = place;
        Dispatcher.UIThread.RunJobs();

        return Scroller(window).Offset;
    }

    // The line at the top of the view, and how far down it the view begins.
    private static (int Line, double Into) Top(MainWindow window)
    {
        AvaloniaEdit.Rendering.TextView view = Pane(window).EditorControl.TextArea.TextView;
        view.EnsureVisualLines();
        AvaloniaEdit.Rendering.VisualLine first = view.VisualLines[0];

        return (first.FirstDocumentLine.LineNumber, Math.Round(view.ScrollOffset.Y - first.VisualTop, 3));
    }

    private static MainWindow Show(EditorHarness harness)
    {
        MainWindow window = new() { DataContext = harness.Window, Width = 1000, Height = 700 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        return window;
    }

    private static EditorPaneView Pane(MainWindow window) => window.GetVisualDescendants().OfType<EditorPaneView>().First();

    private static ScrollViewer Scroller(MainWindow window)
        => Pane(window).EditorControl.GetVisualDescendants().OfType<ScrollViewer>().First();
}
