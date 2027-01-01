using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Core.Hex;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// A hex view on its own, without a tab or a pane: its keys, and its place when the bytes under it are replaced.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class HexViewReplaceTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void Replace_KeepsTheRow_TheSelection_AndTheScroll()
        => fixture.RunAsync(async () =>
        {
            HexViewModel hex = new(Bytes(0x1000, 1));
            (Window window, HexView view) = Show(hex);
            hex.Row = 60;
            hex.Selection = new HexSelection(0x3C2, 0x3C8, HexColumn.Text);
            await UiWait.SettleAsync();

            // Away from the row, which the list would otherwise bring back.
            view.RowList.Scroll!.Offset = new Vector(0, 700);
            await UiWait.SettleAsync();
            double offset = view.RowList.Scroll.Offset.Y;
            Assert.InRange(offset, 690, 710);
            string top = TopRow(view);

            hex.Replace(Bytes(0x1100, 2));
            await UiWait.SettleAsync();

            Assert.Equal(60, hex.Row);
            Assert.Equal(60, view.RowList.SelectedIndex);
            Assert.Equal(new HexSelection(0x3C2, 0x3C8, HexColumn.Text), hex.Selection);
            Assert.Equal(offset, view.RowList.Scroll.Offset.Y);
            Assert.Equal(top[..8], TopRow(view)[..8]);
            Assert.Contains("02 02", TopRow(view), System.StringComparison.Ordinal);

            // Shorter than where it was: as near as there is.
            hex.Replace(Bytes(0x3C4, 3));
            await UiWait.SettleAsync();
            Assert.Equal(60, hex.Row);
            Assert.Equal(new HexSelection(0x3C2, 0x3C3, HexColumn.Text), hex.Selection);

            hex.Replace(Bytes(0x20, 4));
            await UiWait.SettleAsync();
            Assert.Equal(1, hex.Row);
            Assert.Null(hex.Selection);
            Assert.Equal(0, view.RowList.Scroll.Offset.Y);

            hex.Replace(Bytes(0, 5));
            Assert.Equal(-1, hex.Row);
            window.Close();
        });

    [Fact]
    public void Clear_ForgetsThePlace()
        => fixture.RunAsync(async () =>
        {
            HexViewModel hex = new(Bytes(0x1000, 1));
            (Window window, HexView view) = Show(hex);
            hex.Row = 200;
            view.GoTo(200);
            hex.Selection = HexSelection.At(3, HexColumn.Hex);
            await UiWait.SettleAsync();

            hex.Clear();
            hex.Replace(Bytes(0x1000, 1));
            await UiWait.SettleAsync();

            Assert.Equal(-1, hex.Row);
            Assert.Null(hex.Selection);
            Assert.Equal(0, view.RowList.Scroll!.Offset.Y);
            window.Close();
        });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithoutAPane_VimsMotionsMove_AndItsOtherKeysDoNothing(bool vim)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.VimEnabled = vim);
            HexViewModel hex = new(Bytes(0x1000, 1));
            (Window window, HexView view) = Show(hex);
            view.Attach(harness.Vim);
            view.FocusRows();
            await UiWait.SettleAsync();
            Assert.Equal(0, hex.Row);

            window.KeyTextInput("jjjk");
            Assert.Equal(vim ? 2 : 0, hex.Row);
            window.KeyTextInput("G");
            Assert.Equal(vim ? 0xFF : 0, hex.Row);
            window.KeyTextInput(":q");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.Control);
            window.KeyTextInput("gg");
            Assert.Equal(0, hex.Row);

            // The list's own keys, either way.
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.Equal(1, hex.Row);
            Dispatcher.UIThread.RunJobs();
            window.Close();
        });

    private static HexDocument Bytes(int length, byte value) => new(new MemoryByteSource(Enumerable.Repeat(value, length).ToArray()));

    private static (Window Window, HexView View) Show(HexViewModel hex)
    {
        HexView view = new() { DataContext = hex };
        Window window = new() { Width = 700, Height = 300, Content = view };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        return (window, view);
    }

    private static string TopRow(HexView view)
        => view.RowList.GetRealizedContainers()
            .Where(container => container.IsVisible)
            .Select(container => (Top: container.TranslatePoint(default, view)!.Value.Y, Row: container.GetVisualDescendants().OfType<HexRowBlock>().Single().Text!))
            .Where(row => row.Top > -5)
            .MinBy(row => row.Top)
            .Row;
}
