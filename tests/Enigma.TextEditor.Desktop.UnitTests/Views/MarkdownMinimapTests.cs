using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// The minimap beside the Markdown preview, over blocks of very different heights: where it scrolls to, and what its
/// window says while the heights of most blocks are not known.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class MarkdownMinimapTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void ThePreview_HasTheMinimap_InsteadOfTheVerticalScrollbar()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Uneven(60));
            EditorMinimap map = host.View.MinimapControl;

            Assert.True(map.IsEffectivelyVisible);
            Assert.Equal(36, map.Bounds.Width);
            Assert.Equal(host.View.Bounds.Size, new Size(Scroll(host).Bounds.Width + 36, map.Bounds.Height));
            Assert.Equal(ScrollBarVisibility.Hidden, Scroll(host).VerticalScrollBarVisibility);
            Assert.Equal(double.NaN, map.CaretPosition);
            Assert.Equal(0, map.ViewportStart);
            Assert.InRange(map.ViewportEnd, 0.001, 0.2);
        });

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.37)]
    [InlineData(0.5)]
    [InlineData(0.8)]
    public void APress_BringsTheTextThere_ToTheMiddle(double share)
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Uneven(120));
            EditorMinimap map = host.View.MinimapControl;

            Press(host, share);
            await UiWait.SettleAsync();

            (int index, double within) = host.Preview.PlaceAt(share);
            Control block = List(host).ContainerFromIndex(index)!;
            double place = block.TranslatePoint(new Point(0, block.Bounds.Height * within), Scroll(host))!.Value.Y;
            Assert.Equal(Scroll(host).Viewport.Height / 2, place, 2.0);
            Assert.InRange(share, map.ViewportStart, map.ViewportEnd);
        });

    [Fact]
    public void TheEndsOfTheMap_AreTheEndsOfTheDocument()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Uneven(120) + "\n\nThe end.");
            ScrollViewer scroll = Scroll(host);

            Press(host, 1);
            await UiWait.SettleAsync();
            Control last = List(host).ContainerFromIndex(host.Preview.Blocks.Count - 1)!;
            Assert.Contains("The end.", host.Texts());
            Assert.InRange(last.TranslatePoint(new Point(0, last.Bounds.Height), scroll)!.Value.Y, 0, scroll.Viewport.Height);
            Assert.Equal(scroll.Extent.Height - scroll.Viewport.Height, scroll.Offset.Y, 1.0);
            Assert.Equal(1, host.View.MinimapControl.ViewportEnd);

            Press(host, 0);
            await UiWait.SettleAsync();
            Assert.Equal(0, scroll.Offset.Y);
            Assert.Equal(0, host.View.MinimapControl.ViewportStart);
            Assert.Contains("Section 0", host.Texts());
        });

    [Fact]
    public void Dragging_KeepsTheWindowUnderThePointer()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Uneven(120));
            EditorMinimap map = host.View.MinimapControl;
            host.Window.MouseDown(On(host, 0.05), MouseButton.Left);

            for (int step = 2; step <= 20; step++)
            {
                double share = step * 0.05;
                host.Window.MouseMove(On(host, share), RawInputModifiers.LeftMouseButton);
                await UiWait.SettleAsync();

                Assert.InRange(share, map.ViewportStart - 0.001, map.ViewportEnd + 0.001);
            }

            host.Window.MouseUp(On(host, 1), MouseButton.Left);
            host.Window.MouseMove(On(host, 0.3), RawInputModifiers.None);
            await UiWait.SettleAsync();
            Assert.Equal(1, map.ViewportEnd);
        });

    [Fact]
    public void MovesThatArriveFasterThanTheViewScrolls_GoToTheLastOne_Once()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Uneven(120));
            EditorMinimap map = host.View.MinimapControl;
            int scrolls = 0;
            Press(host, 0.2);
            await UiWait.SettleAsync();
            double offset = Scroll(host).Offset.Y;
            Scroll(host).ScrollChanged += (_, _) => scrolls++;

            for (int move = 1; move <= 60; move++)
            {
                map.RequestScrollTo(map.Bounds.Height * (0.2 + (move * 0.01)));
            }

            Assert.Equal(offset, Scroll(host).Offset.Y);
            await UiWait.SettleAsync();
            Assert.InRange(0.8, map.ViewportStart, map.ViewportEnd);
            Assert.InRange(scrolls, 1, 10);
        });

    [Fact]
    public void TheWheel_NeverMovesTheWindowBack_AndIsTheSameOverTheMap()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Uneven(40));
            EditorMinimap map = host.View.MinimapControl;
            ScrollViewer scroll = Scroll(host);

            host.Window.MouseWheel(new Point(20, 20), new Vector(0, -2));
            await UiWait.SettleAsync();
            double over = scroll.Offset.Y;
            host.Window.MouseWheel(On(host, 0.9), new Vector(0, -2));
            await UiWait.SettleAsync();
            Assert.True(over > 0);
            Assert.Equal(over * 2, scroll.Offset.Y, 1.0);

            (double Start, double End) last = (map.ViewportStart, map.ViewportEnd);

            for (int notch = 0; (notch < 1000) && (map.ViewportEnd < 1); notch++)
            {
                host.Window.MouseWheel(On(host, 0.5), new Vector(0, -4));
                await UiWait.SettleAsync();
                Assert.True((map.ViewportStart >= last.Start) && (map.ViewportEnd >= last.End), $"back from {last} to {(map.ViewportStart, map.ViewportEnd)}");
                last = (map.ViewportStart, map.ViewportEnd);
            }

            Assert.Equal(1, map.ViewportEnd);
        });

    [Fact]
    public void AnEdit_AResize_AndTheFontSize_AreFollowed()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Uneven(40));
            EditorMinimap map = host.View.MinimapControl;
            double end = map.ViewportEnd;

            // Far below what is on screen: nothing moves there, and the window is a smaller part of the text.
            await host.EditAsync(host.Document.Document.TextLength, 0, string.Concat(Enumerable.Repeat("\n\nmore", 2_000)));
            Assert.Equal(0, map.ViewportStart);
            Assert.InRange(map.ViewportEnd, end * 0.1, end * 0.9);

            end = map.ViewportEnd;
            host.Window.Height = 400;
            await UiWait.SettleAsync();
            Assert.InRange(map.ViewportEnd, end * 0.1, end * 0.9);

            end = map.ViewportEnd;
            host.Preferences.FontSize *= 2;
            await UiWait.SettleAsync();
            Assert.InRange(map.ViewportEnd, end * 0.1, end * 0.9);
        });

    [Fact]
    public void AnEditInPlace_ThatChangesNoHeight_IsFollowed()
        => fixture.RunAsync(async () =>
        {
            string code = $"```\n{new string('x', 200)}\n```";
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(string.Join("\n\n", Enumerable.Repeat(code, 40)));
            double extent = Scroll(host).Extent.Height;
            double end = host.View.MinimapControl.ViewportEnd;

            // A line of code does not wrap: longer, it is as tall as before.
            await host.EditAsync(4, 0, new string('y', 4_000));

            Assert.Equal(extent, Scroll(host).Extent.Height);
            Assert.True(host.View.MinimapControl.ViewportEnd > end + 0.1);
        });

    [Fact]
    public void AShortText_IsAllOnScreen_AndAMessageHasNoMap()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("# Head\n\ntext");
            EditorMinimap map = host.View.MinimapControl;
            Assert.Equal((0, 1), (map.ViewportStart, map.ViewportEnd));
            Press(host, 0.9);
            await UiWait.SettleAsync();
            Assert.Equal(0, Scroll(host).Offset.Y);

            await host.EditAsync(0, host.Document.Document.TextLength, string.Empty);
            Assert.NotNull(host.Preview.Message);
            Assert.False(map.IsVisible);
            Assert.Equal((0, 1), (map.ViewportStart, map.ViewportEnd));

            await host.EditAsync(0, 0, Uneven(40));
            Assert.True(map.IsVisible);
            Assert.InRange(map.ViewportEnd, 0.001, 0.5);
        });

    [Fact]
    public void APress_GivesThePreviewTheKeyboard()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Uneven(60));
            Press(host, 0.5);
            await UiWait.SettleAsync();
            double offset = Scroll(host).Offset.Y;
            Assert.Same(Scroll(host), host.Window.FocusManager!.GetFocusedElement());

            host.Window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            await UiWait.SettleAsync();
            Assert.True(Scroll(host).Offset.Y > offset);
        });

    [Fact]
    public void TheSetting_BringsTheScrollbarBack_AtOnce()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Uneven(60));

            host.Preferences.ShowMinimap = false;
            await UiWait.SettleAsync();
            Assert.False(host.View.MinimapControl.IsVisible);
            Assert.Equal(ScrollBarVisibility.Auto, Scroll(host).VerticalScrollBarVisibility);
            Assert.Equal(host.View.Bounds.Width, Scroll(host).Bounds.Width);

            host.Preferences.ShowMinimap = true;
            await UiWait.SettleAsync();
            Assert.True(host.View.MinimapControl.IsVisible);
            Assert.Equal(ScrollBarVisibility.Hidden, Scroll(host).VerticalScrollBarVisibility);
        });

    [Fact]
    public void ALongDocument_StillBuildsOnlyWhatIsOnScreen()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Uneven(2_000));

            foreach (double share in (double[])[0.5, 0.9, 0.2, 1])
            {
                Press(host, share);
                await UiWait.SettleAsync();
                Assert.InRange(host.All<MarkdownBlockView>().Count, 2, 200);
            }
        });

    [Fact]
    public void AShare_AndItsPlace_AreEachOthersInverse()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("\n\n# One\n\ntext of it\n\n- a\n- b\n\n\n");
            MarkdownPreviewViewModel preview = host.Preview;

            Assert.Equal(0, preview.ShareAt(0, 0));
            Assert.Equal(1, preview.ShareAt(preview.Blocks.Count - 1, 1));
            Assert.Equal((0, 0), preview.PlaceAt(0));
            Assert.Equal((preview.Blocks.Count - 1, 1), preview.PlaceAt(1));

            for (int index = 0; index < preview.Blocks.Count; index++)
            {
                (int found, double within) = preview.PlaceAt(preview.ShareAt(index, 0.5));
                Assert.Equal(index, found);
                Assert.Equal(0.5, within, 6);
            }
        });

    // Headings of one line, paragraphs of a few, and every fifth section a listing taller than the window.
    private static string Uneven(int sections)
    {
        List<string> blocks = [];

        for (int section = 0; section < sections; section++)
        {
            blocks.Add($"## Section {section}");
            blocks.Add(string.Concat(Enumerable.Repeat($"Words of section {section}. ", 1 + (section % 7 * 3))));

            if (section % 5 == 4)
            {
                blocks.Add($"```\n{string.Join('\n', Enumerable.Range(0, 60).Select(line => $"code {section}.{line}"))}\n```");
            }
        }

        return string.Join("\n\n", blocks);
    }

    private static ScrollViewer Scroll(MarkdownPreviewHost host) => host.View.FindControl<ScrollViewer>("Scroll")!;

    private static ItemsControl List(MarkdownPreviewHost host) => host.View.FindControl<ItemsControl>("BlockList")!;

    // A place on the strip, as a share of its height.
    private static Point On(MarkdownPreviewHost host, double share)
        => host.View.MinimapControl.TranslatePoint(new Point(18, host.View.MinimapControl.Bounds.Height * share), host.Window)!.Value;

    private static void Press(MarkdownPreviewHost host, double share)
    {
        // The last pixel is on the strip, the one past it is not.
        Point place = On(host, share);
        place = place.WithY(Math.Min(place.Y, host.View.MinimapControl.Bounds.Height - 0.5));
        host.Window.MouseDown(place, MouseButton.Left);
        host.Window.MouseUp(place, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}
