using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// The menus' Cut, Copy and Paste with vim on, and a press inside a selection (BUG-B555): neither may leave the engine
/// in a visual mode over text that has changed under it.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class VimMenuEditViewTests(HeadlessAvaloniaFixture fixture)
{
    private const string Text = "alpha beta\n";

    [Fact]
    public void Cut_FromTheEditorsMenu_InVisualMode_TakesTheTextOut_AndEndsTheMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = VimPointerViewTests.Show(harness);
            EditorPaneView pane = Pane(window);
            Keys(window, "ve");
            Assert.Equal("VISUAL", VimPointerViewTests.ModeText(window));
            Assert.Equal("alpha", pane.EditorControl.SelectedText);

            Click(Item(pane, "MenuCut"));
            await UiWait.UntilAsync(() => pane.EditorControl.Document.Text == " beta\n", "Cut took the selection");

            Assert.Equal("NORMAL", VimPointerViewTests.ModeText(window));
            Assert.True(pane.EditorControl.TextArea.Selection.IsEmpty);

            // Normal mode acts on the text that is there now: x deletes the character under the block.
            Keys(window, "x");
            Assert.Equal("beta\n", pane.EditorControl.Document.Text);
            window.Close();
        });

    [Fact]
    public void Copy_FromTheEditorsMenu_InVisualMode_KeepsTheText_AndEndsTheMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = VimPointerViewTests.Show(harness);
            EditorPaneView pane = Pane(window);
            Keys(window, "V");
            Assert.Equal("V-LINE", VimPointerViewTests.ModeText(window));

            Click(Item(pane, "MenuCopy"));

            Assert.Equal("NORMAL", VimPointerViewTests.ModeText(window));
            Assert.True(pane.EditorControl.TextArea.Selection.IsEmpty);
            Assert.Equal(Text, pane.EditorControl.Document.Text);

            // gv brings the selection the menu ended back.
            Keys(window, "gv");
            Assert.Equal("V-LINE", VimPointerViewTests.ModeText(window));
            window.Close();
        });

    [Fact]
    public void Paste_FromTheEditMenu_OverAVisualSelection_ReplacesIt_AndEndsTheMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = VimPointerViewTests.Show(harness);
            EditorPaneView pane = Pane(window);
            Keys(window, "ve");
            Click(EditMenuItem(window, "_Copy"));
            Assert.Equal("NORMAL", VimPointerViewTests.ModeText(window));

            Keys(window, "wve");
            Assert.Equal("beta", pane.EditorControl.SelectedText);
            Click(EditMenuItem(window, "_Paste"));
            await UiWait.UntilAsync(() => pane.EditorControl.Document.Text == "alpha alpha\n", "Paste replaced the selection");

            Assert.Equal("NORMAL", VimPointerViewTests.ModeText(window));
            Assert.True(pane.EditorControl.TextArea.Selection.IsEmpty);
            window.Close();
        });

    [Fact]
    public void Cut_FromTheEditorsMenu_InNormalMode_LeavesTheModeAlone()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = VimPointerViewTests.Show(harness);
            EditorPaneView pane = Pane(window);
            Keys(window, "i");
            pane.EditorControl.Select(0, 6);

            Click(Item(pane, "MenuCut"));
            await UiWait.UntilAsync(() => pane.EditorControl.Document.Text == "beta\n", "Cut took the selection");

            Assert.Equal("INSERT", VimPointerViewTests.ModeText(window));
            window.Close();
        });

    [Fact]
    public void WithVimOn_TheEditorStillTakesWhatIsDroppedOnIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = VimPointerViewTests.Show(harness);
            EditorPaneView pane = Pane(window);

            // Turning the editor's text drag-and-drop off would also make its text refuse every drop, files included.
            Assert.True(pane.EditorControl.Options.EnableTextDragDrop);
            Assert.True(DragDrop.GetAllowDrop(pane.EditorControl.TextArea));
            window.Close();
        });

    [Fact]
    public void WithVimOn_PressingInsideASelectionAndDragging_SelectsAnew_RatherThanMovingTheText()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = VimPointerViewTests.Show(harness);
            EditorPaneView pane = Pane(window);
            Keys(window, "ve");

            VimPointerViewTests.Drag(
                window,
                VimPointerViewTests.Before(window, line: 1, column: 3),
                VimPointerViewTests.Before(window, line: 1, column: 9));

            Assert.Equal(Text, pane.EditorControl.Document.Text);
            Assert.Equal("VISUAL", VimPointerViewTests.ModeText(window));
            Assert.Equal("pha be", pane.EditorControl.SelectedText);
            window.Close();
        });

    private static void Keys(MainWindow window, string keys)
    {
        foreach (char key in keys)
        {
            window.KeyTextInput(key.ToString());
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static EditorPaneView Pane(MainWindow window) => window.GetVisualDescendants().OfType<EditorPaneView>().Single();

    private static MenuItem Item(EditorPaneView pane, string name)
        => pane.FindControl<MenuItem>(name) ?? throw new Xunit.Sdk.XunitException($"No menu item {name}.");

    private static MenuItem EditMenuItem(MainWindow window, string header)
        => window.GetLogicalDescendants().OfType<MenuItem>().First(item => (string?)item.Header == header && item.FindLogicalAncestorOfType<ContextMenu>() is null);

    private static void Click(MenuItem item)
    {
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }
}
