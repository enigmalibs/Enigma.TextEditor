using System.Linq;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// An emoji typed into the real editor: its halves arrive together and go together, whichever of the editor and the engine
/// handles the key.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class VimWholeCharacterViewTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void AnEmojiTypedAndRubbedOut_LeavesNoHalf_AndDotTypesWhatWasLeft()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "z"));
            MainWindow window = Show(harness);

            window.KeyTextInput("i");
            window.KeyTextInput("a");
            window.KeyTextInput("😀");
            window.KeyPress(Key.Back, RawInputModifiers.None, PhysicalKey.Backspace, null);
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            window.KeyTextInput(".");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("aaz", Editor(window).Document.Text);
            window.Close();
        });

    [Fact]
    public void ReplacingAndDeletingOne_InTheEditor()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "ab"));
            MainWindow window = Show(harness);

            window.KeyTextInput("r");
            window.KeyTextInput("😀");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("😀b", Editor(window).Document.Text);

            window.KeyTextInput("x");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("b", Editor(window).Document.Text);
            window.Close();
        });

    private static AvaloniaEdit.TextEditor Editor(MainWindow window)
        => window.GetVisualDescendants().OfType<EditorPaneView>().Single().EditorControl;

    private static MainWindow Show(EditorHarness harness)
    {
        MainWindow window = new() { DataContext = harness.Window };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.GetVisualDescendants().OfType<EditorPaneView>().Single().FocusEditor();
        Dispatcher.UIThread.RunJobs();

        return window;
    }
}
