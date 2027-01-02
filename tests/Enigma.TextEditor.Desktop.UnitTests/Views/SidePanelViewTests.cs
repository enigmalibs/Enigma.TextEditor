using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// The right panel in the real window: its openers, its edge, its buttons, and where the keyboard is.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class SidePanelViewTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void EachOpener_ShowsThePreview_AndTheOthersFollow()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# Head"));
            MainWindow window = Show(harness);
            ToggleButton toggle = window.FindControl<ToggleButton>("MarkdownToggle")!;
            MenuItem item = window.FindControl<MenuItem>("MarkdownPreviewItem")!;
            SidePanelView panel = Panel(window);
            Assert.False(panel.IsVisible);
            Assert.Equal(0, window.SidePanelColumn.ActualWidth);

            // The status bar's button.
            Click(window, toggle);
            await ShownAsync(true);

            // The View menu.
            item.Command!.Execute(null);
            await ShownAsync(false);

            // The shortcut, with the keyboard in the text.
            window.FocusActivePane();
            window.KeyPressQwerty(PhysicalKey.V, RawInputModifiers.Control | RawInputModifiers.Shift);
            await ShownAsync(true);

            // The text's own menu.
            EditorPaneView pane = Assert.Single(window.GetVisualDescendants().OfType<EditorPaneView>());
            Point text = pane.EditorControl.TextArea.TextView.TranslatePoint(new Point(12, 6), window)!.Value;
            window.MouseDown(text, MouseButton.Right);
            window.MouseUp(text, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
            MenuItem own = pane.EditorControl.ContextMenu!.Items.OfType<MenuItem>().Single(menuItem => menuItem.Name == "MenuMarkdownPreview");
            Assert.True(own.IsChecked);
            own.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            pane.EditorControl.ContextMenu.Close();
            await ShownAsync(false);
            Assert.False(own.IsChecked);
            Assert.True(pane.EditorControl.TextArea.IsKeyboardFocusWithin);

            // The mark is still the panel's after the click that turned it.
            Click(window, toggle);
            await ShownAsync(true);
            Assert.True(own.IsChecked);
            window.Close();

            async System.Threading.Tasks.Task ShownAsync(bool shown)
            {
                await UiWait.UntilAsync(() => (panel.IsVisible == shown) && (toggle.IsChecked == shown), $"the panel was {(shown ? "shown" : "hidden")}");
                await UiWait.SettleAsync();
                Assert.Equal(shown, item.IsChecked);
                Assert.Equal(shown, window.SidePanelColumn.ActualWidth > 0);
            }
        });

    [Fact]
    public void TheToggle_IsTheFirstOfTheStatusBar()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# Head"));
            MainWindow window = Show(harness);
            ShellStatusBar bar = window.FindControl<ShellStatusBar>("MainStatusBar")!;

            double[] lefts = [.. bar.GetVisualDescendants().OfType<Control>()
                .Where(control => control is ToggleButton or Button or TextBlock && control.IsEffectivelyVisible && (control.Bounds.Width > 0))
                .Select(control => control.TranslatePoint(default, bar)!.Value.X)];
            ToggleButton toggle = window.FindControl<ToggleButton>("MarkdownToggle")!;

            Assert.Equal(lefts.Min(), toggle.TranslatePoint(default, bar)!.Value.X);
            Assert.True(toggle.TranslatePoint(default, bar)!.Value.X < window.FindControl<ToggleButton>("ExplorerToggle")!.TranslatePoint(default, bar)!.Value.X);
            window.Close();
        });

    [Fact]
    public void TheEdge_Resizes_AndTheWidthComesBack()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# Head"));
            MainWindow window = Show(harness);
            harness.SidePanel.IsMarkdownShown = true;
            await UiWait.SettleAsync();
            double room = window.SidePanelColumn.ActualWidth;
            Assert.Equal(window.FindControl<SplitHost>("Splits")!.Bounds.Width, room, 1.0);

            GridSplitter edge = window.FindControl<GridSplitter>("SidePanelSplitter")!;
            Point grip = edge.TranslatePoint(new Point(edge.Bounds.Width / 2, 200), window)!.Value;
            window.MouseDown(grip, MouseButton.Left);
            window.MouseMove(grip + new Point(150, 0));
            window.MouseUp(grip + new Point(150, 0), MouseButton.Left);
            await UiWait.UntilAsync(() => Math.Abs(window.SidePanelColumn.ActualWidth - (room - 150)) <= 2, "the drag narrowed the panel");
            double dragged = window.SidePanelColumn.ActualWidth;

            Click(window, Panel(window).FindControl<Button>("HideButton")!);
            await UiWait.UntilAsync(() => window.SidePanelColumn.ActualWidth == 0, "the panel was hidden");
            harness.SidePanel.IsMarkdownShown = true;
            await UiWait.UntilAsync(() => Math.Abs(window.SidePanelColumn.ActualWidth - dragged) <= 1, "the panel came back at its width");

            // Never past the room both sides keep.
            grip = edge.TranslatePoint(new Point(edge.Bounds.Width / 2, 200), window)!.Value;
            window.MouseDown(grip, MouseButton.Left);
            window.MouseMove(grip + new Point(2000, 0));
            window.MouseUp(grip + new Point(2000, 0), MouseButton.Left);
            await UiWait.SettleAsync();
            Assert.Equal(MainWindow.SidePanelMinWidth, window.SidePanelColumn.ActualWidth, 1.0);
            window.Close();
        });

    [Fact]
    public void TheSmallestWindow_HasRoomForThePanel_BesideTheExplorer()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# Head"));
            MainWindow window = Show(harness);
            harness.Explorer.IsVisible = true;
            harness.SidePanel.IsMarkdownShown = true;
            window.Width = window.MinWidth;
            window.Height = window.MinHeight;
            await UiWait.SettleAsync();

            Button close = Panel(window).FindControl<Button>("CloseButton")!;
            double right = close.TranslatePoint(new Point(close.Bounds.Width, 0), window)!.Value.X;

            Assert.InRange(right, 0, window.ClientSize.Width);
            window.Close();
        });

    [Fact]
    public void TheCross_ClosesIt_AndThePreviewStartsAfresh()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", string.Join("\n\n", Enumerable.Range(0, 200))));
            MainWindow window = Show(harness);
            harness.SidePanel.IsMarkdownShown = true;
            await UiWait.UntilAsync(() => harness.SidePanel.Markdown.Blocks.Count == 200);
            await UiWait.SettleAsync();
            ScrollViewer scroll = Scroll(window);
            scroll.Offset = new Vector(0, 900);
            await UiWait.SettleAsync();
            double place = scroll.Offset.Y;
            Assert.InRange(place, 890, 910);

            Click(window, Panel(window).FindControl<Button>("HideButton")!);
            await UiWait.SettleAsync();
            harness.SidePanel.IsMarkdownShown = true;
            await UiWait.SettleAsync();
            Assert.Equal(place, scroll.Offset.Y, 1.0);

            Button close = Panel(window).FindControl<Button>("CloseButton")!;
            Assert.True(close.TranslatePoint(default, Panel(window))!.Value.X > Panel(window).Bounds.Width - 40);
            Click(window, close);
            await UiWait.UntilAsync(() => window.SidePanelColumn.ActualWidth == 0, "the panel was closed");
            Assert.Equal(SidePanelContent.None, harness.SidePanel.Content);
            Assert.False(window.FindControl<ToggleButton>("MarkdownToggle")!.IsChecked);

            harness.SidePanel.IsMarkdownShown = true;
            await UiWait.UntilAsync(() => harness.SidePanel.Markdown.Blocks.Count == 200);
            await UiWait.SettleAsync();
            Assert.Equal(0, scroll.Offset.Y);
            window.Close();
        });

    [Fact]
    public void Opened_ItStartsWhereTheCaretIs()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", string.Join("\n\n", Enumerable.Range(0, 300).Select(index => $"Paragraph {index}"))));
            MainWindow window = Show(harness);
            EditorPaneView pane = Assert.Single(window.GetVisualDescendants().OfType<EditorPaneView>());
            pane.EditorControl.CaretOffset = pane.EditorControl.Document.Text.IndexOf("Paragraph 150", StringComparison.Ordinal) + 4;

            harness.SidePanel.IsMarkdownShown = true;
            await UiWait.UntilAsync(() => harness.SidePanel.Markdown.Blocks.Count == 300);
            await UiWait.SettleAsync();

            MarkdownBlockView block = window.GetVisualDescendants().OfType<MarkdownBlockView>().Single(view => view.Block?.Source == "Paragraph 150");
            Assert.Equal(0, block.TranslatePoint(default, Scroll(window))!.Value.Y, 2.0);
            window.Close();
        });

    [Fact]
    public void TheKeyboard_StaysInTheText_GoesToThePanelOnF6_AndComesBack()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# Head"));
            MainWindow window = Show(harness);
            EditorPaneView pane = Assert.Single(window.GetVisualDescendants().OfType<EditorPaneView>());
            window.FocusActivePane();
            Click(window, window.FindControl<ToggleButton>("MarkdownToggle")!);
            await UiWait.SettleAsync();
            Assert.True(pane.EditorControl.TextArea.IsKeyboardFocusWithin);

            Press(Key.F6);
            Assert.True(Panel(window).IsKeyboardFocusWithin);
            Press(Key.F6);
            Assert.True(pane.EditorControl.TextArea.IsKeyboardFocusWithin);

            Press(Key.F6);
            Press(Key.Escape);
            Assert.True(pane.EditorControl.TextArea.IsKeyboardFocusWithin);

            // Put away with the keyboard in it, it gives it back.
            Press(Key.F6);
            harness.SidePanel.CloseCommand.Execute(null);
            await UiWait.UntilAsync(() => pane.EditorControl.TextArea.IsKeyboardFocusWithin, "the text had the keyboard back");

            // Closed, there is nowhere to go.
            Press(Key.F6);
            Assert.True(pane.EditorControl.TextArea.IsKeyboardFocusWithin);
            window.Close();

            void Press(Key key)
            {
                window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
                Dispatcher.UIThread.RunJobs();
            }
        });

    [Fact]
    public void Typing_ReachesThePreview_WithVimOnAndOff()
        => fixture.RunAsync(async () =>
        {
            foreach (bool vim in (bool[])[false, true])
            {
                using EditorHarness harness = new(settings => settings.VimEnabled = vim);
                harness.Workspace.NewDocument();
                MainWindow window = Show(harness);
                window.FocusActivePane();
                window.KeyPressQwerty(PhysicalKey.V, RawInputModifiers.Control | RawInputModifiers.Shift);
                await UiWait.UntilAsync(() => harness.SidePanel.IsMarkdownShown, "the shortcut opened the preview");

                window.KeyTextInput(vim ? "i# Title" : "# Title");
                await UiWait.SettleAsync();
                harness.Clock.Advance(TimeSpan.FromMilliseconds(MarkdownPreviewViewModel.RefreshMilliseconds));
                await UiWait.UntilAsync(() => harness.SidePanel.Markdown.Blocks.Count == 1, "the heading was previewed");
                Assert.EndsWith("Title", harness.SidePanel.Markdown.Blocks[0].Block.Source, StringComparison.Ordinal);
                window.Close();
            }
        });

    [Theory]
    [InlineData(false, "")]
    [InlineData(true, "")]
    [InlineData(true, "i")]
    [InlineData(true, "v")]
    [InlineData(true, "V")]
    public void ABoxTicked_IsOneUndoStep_InEveryMode(bool vim, string keys)
        => fixture.RunAsync(async () =>
        {
            const string Text = "- [ ] one\n\ntext";
            using EditorHarness harness = new(settings => settings.VimEnabled = vim);
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", Text));
            MainWindow window = Show(harness);
            EditorPaneView pane = Assert.Single(window.GetVisualDescendants().OfType<EditorPaneView>());
            DocumentViewModel document = harness.Workspace.ActiveTab!.Document!;
            harness.SidePanel.IsMarkdownShown = true;
            await UiWait.UntilAsync(() => harness.SidePanel.Markdown.Blocks.Count == 2);
            await UiWait.SettleAsync();
            window.FocusActivePane();
            pane.EditorControl.CaretOffset = Text.Length - 2;
            window.KeyTextInput(keys);

            string typed = (keys == "i") || !vim ? "AB" : string.Empty;
            window.KeyTextInput(typed);
            string before = document.Document.Text;
            Assert.Equal(typed.Length + Text.Length, before.Length);
            string mode = harness.StatusBar.ModeText;
            int caret = pane.EditorControl.CaretOffset;

            Click(window, Assert.Single(window.GetVisualDescendants().OfType<CheckBox>(), box => box.Classes.Contains("mdTask")));
            string after = before.Replace("[ ]", "[x]", StringComparison.Ordinal);
            Assert.Equal(after, document.Document.Text);
            Assert.Equal(mode, harness.StatusBar.ModeText);
            Assert.Equal(caret, pane.EditorControl.CaretOffset);

            // From the panel, where the keyboard now is: the tick alone is taken back, and put again.
            Assert.True(Panel(window).IsKeyboardFocusWithin);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(before, document.Document.Text);
            window.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.Control);
            Assert.Equal(after, document.Document.Text);
            Assert.True(Panel(window).IsKeyboardFocusWithin);
            window.Close();
        });

    [Fact]
    public void CtrlWheel_OverThePanel_Zooms()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# Head"));
            MainWindow window = Show(harness);
            harness.SidePanel.IsMarkdownShown = true;
            await UiWait.SettleAsync();
            double size = harness.Preferences.FontSize;

            window.MouseWheel(Panel(window).TranslatePoint(new Point(60, 200), window)!.Value, new Vector(0, 1), RawInputModifiers.Control);
            await UiWait.UntilAsync(() => harness.Preferences.FontSize > size, "the text grew");
            window.Close();
        });

    [Fact]
    public void OnTheSettingsPage_TheToggleIsAway()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# Head"));
            MainWindow window = Show(harness);
            harness.Shell.ShowSettingsCommand.Execute(null);
            await UiWait.SettleAsync();

            Assert.False(window.FindControl<ToggleButton>("MarkdownToggle")!.IsVisible);
            window.Close();
        });

    private static MainWindow Show(EditorHarness harness)
    {
        MainWindow window = new() { DataContext = harness.Window };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        return window;
    }

    private static SidePanelView Panel(MainWindow window) => window.FindControl<SidePanelView>("SidePanel")!;

    private static ScrollViewer Scroll(MainWindow window) => Panel(window).MarkdownView.FindControl<ScrollViewer>("Scroll")!;

    private static void Click(MainWindow window, Control control)
    {
        Point centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}
