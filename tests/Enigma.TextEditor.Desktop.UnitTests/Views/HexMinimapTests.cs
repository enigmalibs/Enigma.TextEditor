using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Core.Hex;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// The minimap beside the hex rows, in a hex tab and in the right panel: it stands in for the scrollbar in both.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class HexMinimapTests(HeadlessAvaloniaFixture fixture)
{
    private const int RowCount = 4096;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHexView_HasTheMinimap_InsteadOfTheVerticalScrollbar(bool inPanel)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, HexView view) = await ShowAsync(harness, inPanel);

            Assert.True(view.MinimapControl.IsEffectivelyVisible);
            Assert.Equal(36, view.MinimapControl.Bounds.Width);
            Assert.Equal(view.Bounds.Size, new Size(view.RowList.Bounds.Width + 36, view.MinimapControl.Bounds.Height));
            Assert.False(Bar(view).IsEffectivelyVisible);
            Assert.Equal(0, view.MinimapControl.ViewportStart);
            Assert.InRange(view.MinimapControl.ViewportEnd, 0.001, 0.02);
            window.Close();
        });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PressingAndDragging_ScrollsToThatPlace_AndTheWindowFollows(bool inPanel)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, HexView view) = await ShowAsync(harness, inPanel);
            EditorMinimap map = view.MinimapControl;

            window.MouseDown(On(window, map, 0.5), MouseButton.Left);
            await UiWait.SettleAsync();
            Assert.InRange(Middle(view), (RowCount / 2) - 2, (RowCount / 2) + 2);
            Assert.Equal(0.5, (map.ViewportStart + map.ViewportEnd) / 2, 3);

            window.MouseMove(On(window, map, 0.25), RawInputModifiers.LeftMouseButton);
            await UiWait.SettleAsync();
            Assert.InRange(Middle(view), (RowCount / 4) - 2, (RowCount / 4) + 2);

            // Past the end of the strip, the last row is on screen and nothing is below it.
            window.MouseMove(On(window, map, 1.2), RawInputModifiers.LeftMouseButton);
            await UiWait.SettleAsync();
            Assert.Equal(RowCount - 1, Shown(view).Max());
            Assert.Equal(1, map.ViewportEnd, 6);

            window.MouseUp(On(window, map, 1.2), MouseButton.Left);
            window.MouseMove(On(window, map, 0.1), RawInputModifiers.None);
            await UiWait.SettleAsync();
            Assert.Equal(1, map.ViewportEnd, 6);

            window.MouseDown(On(window, map, 0), MouseButton.Left);
            window.MouseUp(On(window, map, 0), MouseButton.Left);
            await UiWait.SettleAsync();
            Assert.Equal(0, view.RowList.Scroll!.Offset.Y);
            window.Close();
        });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheWheelOverTheMinimap_ScrollsAsItDoesOverTheRows(bool inPanel)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, HexView view) = await ShowAsync(harness, inPanel);

            window.MouseWheel(view.RowList.TranslatePoint(new Point(40, 40), window)!.Value, new Vector(0, -3));
            await UiWait.SettleAsync();
            double over = view.RowList.Scroll!.Offset.Y;
            Assert.True(over > 0);

            window.MouseWheel(On(window, view.MinimapControl, 0.9), new Vector(0, -3));
            await UiWait.SettleAsync();
            Assert.Equal(over * 2, view.RowList.Scroll.Offset.Y, 3);

            window.MouseWheel(On(window, view.MinimapControl, 0.9), new Vector(0, 100));
            await UiWait.SettleAsync();
            Assert.Equal(0, view.RowList.Scroll.Offset.Y);
            window.Close();
        });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APress_GivesTheRowsTheKeyboard_AndLeavesTheCurrentRow(bool inPanel)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, HexView view) = await ShowAsync(harness, inPanel);
            view.FocusRows();
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            await UiWait.SettleAsync();
            window.FocusManager!.Focus(null);
            Assert.False(view.RowList.IsKeyboardFocusWithin);

            window.MouseDown(On(window, view.MinimapControl, 0.5), MouseButton.Left);
            window.MouseUp(On(window, view.MinimapControl, 0.5), MouseButton.Left);
            await UiWait.SettleAsync();

            Assert.True(view.RowList.IsKeyboardFocusWithin);
            Assert.Equal(1, view.RowList.SelectedIndex);
            Assert.InRange(Middle(view), (RowCount / 2) - 2, (RowCount / 2) + 2);

            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            await UiWait.SettleAsync();
            Assert.Equal(2, view.RowList.SelectedIndex);
            Assert.Contains(2, Shown(view));
            window.Close();
        });

    [Fact]
    public void TheSetting_SwitchesTheTabAndThePanel_AtOnce()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (MainWindow window, HexView panel) = await ShowAsync(harness, inPanel: true);
            await harness.Workspace.OpenHexAsync(harness.Folder.Write("b.bin", new byte[RowCount * 16]));
            await UiWait.SettleAsync();
            HexView tab = window.GetVisualDescendants().OfType<EditorPaneView>().Single().HexView;

            await harness.SettingsMenu.ToggleMinimapCommand.ExecuteAsync(null);
            await UiWait.SettleAsync();
            Assert.All([tab, panel], view => Assert.False(view.MinimapControl.IsVisible));
            Assert.All([tab, panel], view => Assert.Equal(ScrollBarVisibility.Auto, ScrollViewer.GetVerticalScrollBarVisibility(view.RowList)));
            Assert.True(Bar(tab).IsEffectivelyVisible);
            Assert.Equal(tab.Bounds.Width, tab.RowList.Bounds.Width);

            await harness.SettingsMenu.ToggleMinimapCommand.ExecuteAsync(null);
            await UiWait.SettleAsync();
            Assert.All([tab, panel], view => Assert.True(view.MinimapControl.IsVisible));
            Assert.All([tab, panel], view => Assert.Equal(ScrollBarVisibility.Hidden, ScrollViewer.GetVerticalScrollBarVisibility(view.RowList)));
            window.Close();
        });

    [Fact]
    public void TheCurrentRow_IsMarked_AndTheMarkFollowsIt()
        => fixture.RunAsync(async () =>
        {
            HexViewModel hex = new(Bytes(100));
            HexView view = new() { DataContext = hex, ShowMinimap = true };
            Window window = new() { Width = 700, Height = 300, Content = view };
            window.Show();
            await UiWait.SettleAsync();
            Assert.Equal(double.NaN, view.MinimapControl.CaretPosition);

            view.FocusRows();
            Assert.Equal(0, view.MinimapControl.CaretPosition);
            view.GoTo(50);
            await UiWait.SettleAsync();
            Assert.Equal(0.5, view.MinimapControl.CaretPosition);
            Assert.InRange(0.5, view.MinimapControl.ViewportStart, view.MinimapControl.ViewportEnd);

            // The same row of more bytes, then of fewer than there were rows.
            hex.Replace(Bytes(200));
            Assert.Equal(0.25, view.MinimapControl.CaretPosition);
            hex.Replace(Bytes(4));
            await UiWait.SettleAsync();
            Assert.Equal(0.75, view.MinimapControl.CaretPosition);
            Assert.Equal((0, 1), (view.MinimapControl.ViewportStart, view.MinimapControl.ViewportEnd));

            hex.Clear();
            await UiWait.SettleAsync();
            Assert.Equal(double.NaN, view.MinimapControl.CaretPosition);
            Assert.Equal((0, 1), (view.MinimapControl.ViewportStart, view.MinimapControl.ViewportEnd));

            // Another tab's bytes, at their own row.
            view.DataContext = new HexViewModel(Bytes(10)) { Row = 9 };
            Assert.Equal(0.9, view.MinimapControl.CaretPosition);
            window.Close();
        });

    [Fact]
    public void AcrossALargeFile_APressReadsOnlyWhatItShows()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            EditorTabViewModel tab = (await harness.Workspace.OpenHexAsync(harness.Folder.Write("big.bin", new byte[8 * 1024 * 1024])))!;
            MainWindow window = Show(harness);
            HexView view = window.GetVisualDescendants().OfType<EditorPaneView>().Single().HexView;
            int before = tab.Document.Hex!.Rows.PagesRead;

            window.MouseDown(On(window, view.MinimapControl, 0.5), MouseButton.Left);
            window.MouseUp(On(window, view.MinimapControl, 0.5), MouseButton.Left);
            await UiWait.SettleAsync();

            Assert.InRange(Middle(view), (512 * 1024 / 2) - 300, (512 * 1024 / 2) + 300);
            Assert.InRange(tab.Document.Hex.Rows.PagesRead - before, 1, 4);
            Assert.InRange(view.RowList.GetRealizedContainers().Count(), 10, 200);
            window.Close();
        });

    // A file of 4096 rows, in a hex tab or as a text beside its bytes.
    private static async Task<(MainWindow Window, HexView View)> ShowAsync(EditorHarness harness, bool inPanel)
    {
        if (!inPanel)
        {
            await harness.Workspace.OpenHexAsync(harness.Folder.Write("a.bin", new byte[RowCount * 16]));
            MainWindow window = Show(harness);

            return (window, window.GetVisualDescendants().OfType<EditorPaneView>().Single().HexView);
        }

        await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", string.Concat(Enumerable.Repeat("0123456789abcde\n", RowCount))));
        MainWindow shown = Show(harness);
        HexView view = shown.FindControl<SidePanelView>("SidePanel")!.HexView;
        harness.SidePanel.IsHexShown = true;
        await UiWait.UntilAsync(() => view.RowList.ItemCount == RowCount, "the panel showed the bytes");
        await UiWait.SettleAsync();

        return (shown, view);
    }

    private static MainWindow Show(EditorHarness harness)
    {
        MainWindow window = new() { DataContext = harness.Window, Width = 1100, Height = 700 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        return window;
    }

    private static HexDocument Bytes(int rows) => new(new MemoryByteSource(new byte[rows * HexFormatter.BytesPerRow]));

    // A place on the strip, as a share of its height.
    private static Point On(Window window, EditorMinimap map, double share)
        => map.TranslatePoint(new Point(map.Bounds.Width / 2, map.Bounds.Height * share), window)!.Value;

    private static ScrollBar Bar(HexView view)
        => view.RowList.GetVisualDescendants().OfType<ScrollBar>().Single(bar => bar.Orientation == Orientation.Vertical);

    private static int[] Shown(HexView view)
        => [.. view.RowList.GetRealizedContainers()
            .Where(row => row.IsVisible
                && row.TranslatePoint(new Point(0, row.Bounds.Height / 2), view) is { } middle
                && (middle.Y >= 0)
                && (middle.Y <= view.Bounds.Height))
            .Select(view.RowList.IndexFromContainer)];

    private static double Middle(HexView view) => (Shown(view).Min() + Shown(view).Max()) / 2.0;
}
