using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// The tooltips of the title bar's buttons and of the navigation bar's entries open beside their item: one over an item
/// takes the click that was meant for it. The library places them, and nothing in the editor's window may undo that.
/// </summary>
/// <remarks>
/// On the headless platform a tooltip is an overlay in the window, so it is in the same coordinates as the items and a
/// press meets it as on a desktop.
/// </remarks>
[Collection(HeadlessCollection.Name)]
public sealed class ToolTipPlacementTests(HeadlessAvaloniaFixture fixture)
{
    /// <summary>Where the pointer rests on an item, as shares of its size: a tooltip that follows the pointer covers
    /// something else in each.</summary>
    private static readonly Point[] Rests = [new(0.5, 0.15), new(0.5, 0.5), new(0.75, 0.75)];

    [Fact]
    public void TheTooltipOfATitleBarButton_CoversNoButton()
        => Run(_ => { }, (_, window) => AssertNoTooltipCoversAnItemAsync(window, TitleBarButtons(window)));

    [Theory]
    [InlineData(NavigationBarSide.Left)]
    [InlineData(NavigationBarSide.Right)]
    [InlineData(NavigationBarSide.Top)]
    [InlineData(NavigationBarSide.Bottom)]
    public void TheTooltipOfAnEntry_CoversNoEntry_WhateverTheSideOfTheBar(NavigationBarSide side)
        => Run(settings => settings.NavigationBarSide = side, (_, window) => AssertNoTooltipCoversAnItemAsync(window, Entries(window)));

    [Fact]
    public void WithATooltipOpen_TheFirstPressOnTheNextButton_ReachesIt()
        => Run(_ => { }, async (harness, window) =>
        {
            Control[] buttons = TitleBarButtons(window);

            // High and at the right of the theme button: a tooltip 20 px below the pointer lies over the middle of the
            // next one.
            await HoverAsync(window, buttons[0], new Point(0.9, 0.02));
            await PressAsync(window, buttons[1]);

            Assert.Equal(1, harness.About.Shown);
        });

    [Fact]
    public void WithTheBarAtTheTop_TheTooltipOfAnEntry_LeavesTheMenuAbove_ToTheFirstPress()
        => Run(settings => settings.NavigationBarSide = NavigationBarSide.Top, async (_, window) =>
        {
            Menu menu = window.FindControl<Menu>("MainMenu")!;
            MenuItem file = menu.Items.OfType<MenuItem>().First();

            foreach (Control entry in Entries(window))
            {
                Rect tooltip = await HoverAsync(window, entry, new Point(0.5, 0.5));
                Assert.False(tooltip.Intersects(Area(menu, window)), $"The tooltip at {tooltip} covers the menu at {Area(menu, window)}.");
            }

            await HoverAsync(window, Entries(window)[0], new Point(0.5, 0.05));
            await PressAsync(window, file);

            Assert.True(file.IsSubMenuOpen, "The first press opened the File menu.");
            file.Close();
        });

    [Fact]
    public void TheTooltipOfAnEntry_FollowsTheBar_WhenItChangesSides()
        => Run(_ => { }, async (harness, window) =>
        {
            foreach ((NavigationBarSide side, PlacementMode placement) in new[]
            {
                (NavigationBarSide.Left, PlacementMode.Right),
                (NavigationBarSide.Top, PlacementMode.Bottom),
                (NavigationBarSide.Bottom, PlacementMode.Top),
                (NavigationBarSide.Right, PlacementMode.Right),
            })
            {
                await harness.SettingsMenu.SetNavigationBarSideAsync(side);
                await UiWait.SettleAsync();

                Assert.All(Entries(window), entry => Assert.Equal(placement, ToolTip.GetPlacement(entry)));
            }
        });

    /// <summary>Runs a test on the editor's window, and closes it whatever comes of it: a tooltip left open by a test
    /// that failed changes what the next one sees.</summary>
    private void Run(Action<AppSettings> configure, Func<EditorHarness, MainWindow, Task> test)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(configure);
            MainWindow window = await ShellWindowTests.ShowAsync(harness);

            try
            {
                await test(harness, window);
            }
            finally
            {
                window.Close();
            }
        });

    private static NavigationItem[] Entries(MainWindow window)
    {
        NavigationItem[] entries = [.. window.Rail.GetVisualDescendants().OfType<NavigationItem>().OrderBy(entry => entry.Header as string)];
        Assert.Equal([ShellViewModel.FilesHeader, ShellViewModel.SettingsHeader], entries.Select(entry => entry.Header));
        return entries;
    }

    private static Control[] TitleBarButtons(MainWindow window)
        => [.. new[] { "ThemeButton", "AboutButton", "SettingsButton" }.Select(name => window.FindControl<ShellTitleBarButton>(name)!)];

    private static async Task AssertNoTooltipCoversAnItemAsync(MainWindow window, IReadOnlyList<Control> items)
    {
        foreach (Control hovered in items)
        {
            foreach (Point rest in Rests)
            {
                Rect tooltip = await HoverAsync(window, hovered, rest);

                Assert.All(items, item => Assert.False(
                    tooltip.Intersects(Area(item, window)),
                    $"The tooltip at {tooltip} covers the item at {Area(item, window)}."));
            }
        }
    }

    /// <summary>Rests the pointer on an item, and gives where its tooltip opened.</summary>
    private static async Task<Rect> HoverAsync(MainWindow window, Control item, Point rest)
    {
        // Off every item first, so the tooltip opens again for where the pointer now is.
        window.MouseMove(new Point(window.Bounds.Width / 2, window.Bounds.Height / 2));
        await UiWait.UntilAsync(() => !ToolTip.GetIsOpen(item), "the last tooltip closed");

        ToolTip.SetShowDelay(item, 0);
        Rect area = Area(item, window);
        window.MouseMove(new Point(area.X + (area.Width * rest.X), area.Y + (area.Height * rest.Y)));
        await UiWait.UntilAsync(() => ToolTip.GetIsOpen(item), "the tooltip opened");
        await UiWait.SettleAsync();

        Rect tooltip = Area(Assert.Single(window.GetVisualDescendants().OfType<ToolTip>()), window);
        Assert.True((tooltip.Width > 0) && (tooltip.Height > 0), "The tooltip has a size.");
        return tooltip;
    }

    private static async Task PressAsync(MainWindow window, Control item)
    {
        Point centre = Area(item, window).Center;
        window.MouseMove(centre);
        await UiWait.SettleAsync();
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        await UiWait.SettleAsync();
    }

    private static Rect Area(Visual visual, MainWindow window) => new(visual.TranslatePoint(default, window)!.Value, visual.Bounds.Size);
}
