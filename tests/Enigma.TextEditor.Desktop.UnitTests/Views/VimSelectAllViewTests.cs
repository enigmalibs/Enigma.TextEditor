using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// Select all with Vim on, through the real window (BUG-E8C8): in the command modes the whole document in linewise
/// visual mode, so that <c>c</c> after it changes everything; in insert mode and with Vim off, the editor's own select
/// all.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class VimSelectAllViewTests(HeadlessAvaloniaFixture fixture)
{
    private const string Text = "first line\nsecond line\nthird line\n";

    [Fact]
    public void CtrlA_InNormalMode_SelectsTheWholeDocument_InVisualLineMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);

            PressCtrlA(window);

            Assert.Equal("V-LINE", ModeText(window));
            Assert.Equal(Text, Editor(window).SelectedText);
            window.Close();
        });

    [Fact]
    public void CtrlA_ThenC_ChangesTheWholeDocument_InInsertMode()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);

            PressCtrlA(window);
            window.KeyTextInput("c");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("INSERT", ModeText(window));
            Assert.Equal(string.Empty, Editor(window).Document.Text);

            window.KeyTextInput("new");
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("new", Editor(window).Document.Text);
            Assert.Equal("NORMAL", ModeText(window));
            window.Close();
        });

    [Fact]
    public void CtrlA_InVisualMode_SelectsTheWholeDocumentInstead()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);
            window.KeyTextInput("vl");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("VISUAL", ModeText(window));

            PressCtrlA(window);

            Assert.Equal("V-LINE", ModeText(window));
            Assert.Equal(Text, Editor(window).SelectedText);
            window.Close();
        });

    [Fact]
    public void CtrlA_InInsertMode_IsTheEditorsSelectAll_AndInsertModeStays()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);
            window.KeyTextInput("i");
            Dispatcher.UIThread.RunJobs();

            PressCtrlA(window);

            Assert.Equal("INSERT", ModeText(window));
            Assert.Equal(Text, Editor(window).SelectedText);

            window.KeyTextInput("new");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("new", Editor(window).Document.Text);
            window.Close();
        });

    [Fact]
    public void WithVimOff_CtrlAIsTheEditorsSelectAll()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.VimEnabled = false);
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);

            PressCtrlA(window);

            Assert.Equal(Text, Editor(window).SelectedText);

            window.KeyTextInput("new");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("new", Editor(window).Document.Text);
            window.Close();
        });

    [Theory]
    [InlineData("SelectAllItem")]
    [InlineData("MenuSelectAll")]
    public void SelectAllFromAMenu_InNormalMode_SelectsTheWholeDocument_InVisualLineMode_AndCChangesIt(string item)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);

            Click(window, item);

            Assert.Equal("V-LINE", ModeText(window));
            Assert.Equal(Text, Editor(window).SelectedText);

            window.KeyTextInput("c");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("INSERT", ModeText(window));
            Assert.Equal(string.Empty, Editor(window).Document.Text);
            window.Close();
        });

    [Theory]
    [InlineData("SelectAllItem")]
    [InlineData("MenuSelectAll")]
    public void SelectAllFromAMenu_InInsertMode_IsTheEditorsSelectAll_AndInsertModeStays(string item)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);
            window.KeyTextInput("i");
            Dispatcher.UIThread.RunJobs();

            Click(window, item);

            Assert.Equal("INSERT", ModeText(window));
            Assert.Equal(Text, Editor(window).SelectedText);
            window.Close();
        });

    [Theory]
    [InlineData("SelectAllItem")]
    [InlineData("MenuSelectAll")]
    public void WithVimOff_SelectAllFromAMenu_IsTheEditorsSelectAll(string item)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.VimEnabled = false);
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", Text));
            MainWindow window = Show(harness);

            Click(window, item);

            Assert.Equal(Text, Editor(window).SelectedText);

            window.KeyTextInput("new");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("new", Editor(window).Document.Text);
            window.Close();
        });

    // The Edit menu's item is the window's, the editor's own menu's is the pane's.
    private static void Click(MainWindow window, string item)
    {
        MenuItem menu = window.FindControl<MenuItem>(item)
            ?? window.GetVisualDescendants().OfType<EditorPaneView>().Single().FindControl<MenuItem>(item)
            ?? throw new Xunit.Sdk.XunitException($"No menu item {item}.");
        menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static void PressCtrlA(MainWindow window)
    {
        window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();
    }

    private static string? ModeText(MainWindow window) => window.FindControl<TextBlock>("ModeText")?.Text;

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
