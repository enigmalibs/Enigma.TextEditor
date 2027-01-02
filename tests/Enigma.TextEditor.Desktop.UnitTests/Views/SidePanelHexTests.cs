using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Core.Hex;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// The hex view in the right panel of the real window: its openers, and the one place it shares with the preview.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class SidePanelHexTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EachOpener_ShowsTheBytes_OfASavedAndOfAnUntitledDocument(bool saved)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();

            if (saved)
            {
                await harness.Workspace.OpenAsync(harness.Folder.Write("a.cs", "Hello"));
            }
            else
            {
                harness.Workspace.NewDocument();
                harness.Workspace.ActiveDocument!.Document.Text = "Hello";
            }

            MainWindow window = Show(harness);
            SidePanelView panel = window.FindControl<SidePanelView>("SidePanel")!;
            ToggleButton toggle = window.FindControl<ToggleButton>("HexToggle")!;
            MenuItem item = window.FindControl<MenuItem>("HexViewItem")!;
            EditorPaneView pane = Assert.Single(window.GetVisualDescendants().OfType<EditorPaneView>());
            MenuItem own = pane.EditorControl.ContextMenu!.Items.OfType<MenuItem>().Single(menuItem => menuItem.Name == "MenuHexView");

            Click(window, toggle);
            await ShownAsync(true);
            Assert.StartsWith("00000000  48 65 6C 6C 6F", FirstRow(panel), StringComparison.Ordinal);
            Assert.Equal(saved ? "On disk, 5 bytes" : "Not saved yet, 5 bytes", panel.FindControl<TextBlock>("HexCaption")!.Text);

            item.Command!.Execute(null);
            await ShownAsync(false);

            window.FocusActivePane();
            window.KeyPressQwerty(PhysicalKey.H, RawInputModifiers.Control | RawInputModifiers.Shift);
            await ShownAsync(true);
            Assert.Equal("Hello", harness.Workspace.ActiveDocument!.Document.Text);

            Point text = pane.EditorControl.TextArea.TextView.TranslatePoint(new Point(12, 6), window)!.Value;
            window.MouseDown(text, MouseButton.Right);
            window.MouseUp(text, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
            Assert.True(own.IsChecked);
            own.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            pane.EditorControl.ContextMenu.Close();
            await ShownAsync(false);
            window.Close();

            async Task ShownAsync(bool shown)
            {
                await UiWait.UntilAsync(() => (panel.IsVisible == shown) && (!shown || (panel.HexView.RowList.ItemCount > 0)), $"the bytes were {(shown ? "shown" : "hidden")}");
                await UiWait.SettleAsync();
                Assert.Equal(shown, toggle.IsChecked);
                Assert.Equal(shown, item.IsChecked);
            }
        });

    [Fact]
    public void ThePreviewAndTheBytes_TakeEachOthersPlace_NeverBoth()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# Head"));
            MainWindow window = Show(harness);
            SidePanelView panel = window.FindControl<SidePanelView>("SidePanel")!;
            ToggleButton markdown = window.FindControl<ToggleButton>("MarkdownToggle")!;
            ToggleButton hex = window.FindControl<ToggleButton>("HexToggle")!;
            Assert.Equal(markdown.TranslatePoint(new Point(markdown.Bounds.Width, 0), window), hex.TranslatePoint(default, window));

            Click(window, markdown);
            await HoldsAsync(SidePanelContent.Markdown, shown: true);
            double width = window.SidePanelColumn.ActualWidth;

            Click(window, hex);
            await HoldsAsync(SidePanelContent.Hex, shown: true);
            Assert.Equal("Hex View", panel.FindControl<TextBlock>("Header")!.Text);
            Assert.Equal(width, window.SidePanelColumn.ActualWidth);
            Assert.Empty(harness.SidePanel.Markdown.Blocks);

            // Hidden, its place is still taken by the other's button.
            Click(window, hex);
            await HoldsAsync(SidePanelContent.Hex, shown: false);
            Click(window, markdown);
            await HoldsAsync(SidePanelContent.Markdown, shown: true);
            Assert.Null(harness.SidePanel.Hex.Hex.Document);

            harness.SidePanel.ToggleHexCommand.Execute(null);
            await HoldsAsync(SidePanelContent.Hex, shown: true);
            Click(window, panel.FindControl<Button>("CloseButton")!);
            await HoldsAsync(SidePanelContent.None, shown: false);
            window.Close();

            async Task HoldsAsync(SidePanelContent content, bool shown)
            {
                await UiWait.UntilAsync(() => (harness.SidePanel.Content == content) && (panel.IsVisible == shown), $"the panel held {content}");
                await UiWait.SettleAsync();
                Assert.Equal(shown && (content == SidePanelContent.Markdown), markdown.IsChecked);
                Assert.Equal(shown && (content == SidePanelContent.Hex), hex.IsChecked);
                Assert.Equal(shown && (content == SidePanelContent.Markdown), IsOnScreen(panel.MarkdownView));
                Assert.Equal(shown && (content == SidePanelContent.Hex), IsOnScreen(panel.HexView));
            }
        });

    [Fact]
    public void Bytes_AreSelectedAndCopied_InThePanel()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", string.Concat(Enumerable.Repeat("0123456789abcdef", 40))));
            MainWindow window = Show(harness);
            SidePanelView panel = window.FindControl<SidePanelView>("SidePanel")!;
            harness.SidePanel.IsHexShown = true;
            await UiWait.UntilAsync(() => panel.HexView.RowList.ItemCount == 40);
            await UiWait.SettleAsync();

            window.MouseDown(ByteAt(1, 2), MouseButton.Left);
            window.MouseMove(ByteAt(2, 4), RawInputModifiers.LeftMouseButton);
            window.MouseUp(ByteAt(2, 4), MouseButton.Left);
            Assert.Equal(new HexSelection(0x12, 0x24, HexColumn.Hex), harness.SidePanel.Hex.Hex.Selection);

            // The clipboard is the process's: it may hold the text of a test that ran before.
            const string Bytes = "32 33 34 35 36 37 38 39 61 62 63 64 65 66 30 31 32 33 34";
            await window.Clipboard!.SetTextAsync("what was there before");
            window.KeyPressQwerty(PhysicalKey.C, RawInputModifiers.Control);
            string? copied = await UiWait.ValueAsync(() => window.Clipboard!.TryGetTextAsync(), text => text == Bytes);
            Assert.Equal(Bytes, copied);

            // And typing in the text leaves the selection where it is.
            harness.Workspace.ActiveDocument!.Document.Insert(0, "x");
            harness.Clock.Advance(TimeSpan.FromMilliseconds(HexPanelViewModel.RefreshMilliseconds));
            await UiWait.UntilAsync(() => FirstRow(panel).StartsWith("00000000  78 30", StringComparison.Ordinal), "the edit was followed");
            Assert.Equal(new HexSelection(0x12, 0x24, HexColumn.Hex), harness.SidePanel.Hex.Hex.Selection);
            window.Close();

            Point ByteAt(int row, int column)
            {
                HexRowBlock block = panel.HexView.RowList.ContainerFromIndex(row)!.GetVisualDescendants().OfType<HexRowBlock>().Single();
                double x = block.TextLayout.HitTestTextPosition("00000000  ".Length + (column * 3)).Center.X;

                return block.TranslatePoint(new Point(block.Padding.Left + x + 2, block.Bounds.Height / 2), window)!.Value;
            }
        });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheKeyboard_MovesThroughTheRows_AndComesBack(bool vim)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.VimEnabled = vim);
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", new string('a', 640)));
            MainWindow window = Show(harness);
            SidePanelView panel = window.FindControl<SidePanelView>("SidePanel")!;
            EditorPaneView pane = Assert.Single(window.GetVisualDescendants().OfType<EditorPaneView>());
            window.FocusActivePane();
            window.KeyPressQwerty(PhysicalKey.H, RawInputModifiers.Control | RawInputModifiers.Shift);
            await UiWait.UntilAsync(() => panel.HexView.RowList.ItemCount == 40);
            await UiWait.SettleAsync();
            Assert.True(pane.EditorControl.TextArea.IsKeyboardFocusWithin);

            window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
            Assert.True(panel.HexView.RowList.IsKeyboardFocusWithin);
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.Equal(1, harness.SidePanel.Hex.Hex.Row);
            window.KeyTextInput("G");
            Assert.Equal(vim ? 39 : 1, harness.SidePanel.Hex.Hex.Row);

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Assert.True(pane.EditorControl.TextArea.IsKeyboardFocusWithin);
            Assert.Equal(new string('a', 640), harness.Workspace.ActiveDocument!.Document.Text);

            // With nothing to show, the panel still takes the keyboard and gives it back.
            harness.Workspace.NewDocument();
            await UiWait.UntilAsync(() => harness.SidePanel.Hex.Message is not null, "the empty document was seen");
            await UiWait.SettleAsync();
            window.FocusActivePane();
            window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
            Assert.True(panel.IsKeyboardFocusWithin);
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Assert.False(panel.IsKeyboardFocusWithin);
            window.Close();
        });

    [Fact]
    public void AHexTab_HasNeither_AndATabToTheSide_BringsTheBytesBack()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            EditorTabViewModel text = (await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "abc")))!;
            harness.SidePanel.IsHexShown = true;
            await UiWait.UntilAsync(() => harness.SidePanel.Hex.Hex.Document is not null);

            await harness.Workspace.OpenHexAsync(harness.Folder.Write("b.bin", [1, 2, 3]));
            Assert.Equal("This tab already shows the bytes of its file.", harness.SidePanel.Hex.Message);
            Assert.True(harness.SidePanel.CanToggleHex);
            harness.SidePanel.IsHexShown = false;
            Assert.False(harness.SidePanel.CanToggleHex);
            Assert.False(harness.SidePanel.CanToggleMarkdown);

            harness.Workspace.ActivePane.ActiveTab = text;
            Assert.True(harness.SidePanel.CanToggleHex);
            harness.SidePanel.IsHexShown = true;
            await UiWait.UntilAsync(() => harness.SidePanel.Hex.Hex.Document?.Length == 3, "the text's bytes were back");
        });

    [Fact]
    public void ASave_GoesThrough_WhileTheBytesAreShown()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("a.txt", "abc");
            await harness.Workspace.OpenAsync(path);
            harness.SidePanel.IsHexShown = true;
            await UiWait.UntilAsync(() => harness.SidePanel.Hex.Caption == "On disk, 3 bytes");

            harness.Workspace.ActiveDocument!.Document.Insert(3, "é");
            Assert.True(await harness.Workspace.SaveAsync(harness.Workspace.ActiveDocument));
            await UiWait.UntilAsync(() => harness.SidePanel.Hex.Caption == "On disk, 5 bytes", "the saved file was shown");
            Assert.Equal("abcé", Encoding.UTF8.GetString(File.ReadAllBytes(path)));
        });

    private static MainWindow Show(EditorHarness harness)
    {
        MainWindow window = new() { DataContext = harness.Window, Width = 1400, Height = 800 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        return window;
    }

    // A view that was never shown is not in the window yet.
    private static bool IsOnScreen(Control view) => view.IsAttachedToVisualTree() && view.IsEffectivelyVisible;

    private static string FirstRow(SidePanelView panel)
        => panel.HexView.RowList.ContainerFromIndex(0)?.GetVisualDescendants().OfType<HexRowBlock>().Single().Text ?? string.Empty;

    private static void Click(MainWindow window, Control control)
    {
        Point centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}
