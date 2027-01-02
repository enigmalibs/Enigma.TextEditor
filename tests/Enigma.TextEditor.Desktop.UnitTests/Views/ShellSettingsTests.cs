using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// The shell settings in the real window: each changes it at once, is written, and is what the next window starts with.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShellSettingsTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheMenuBar_MovesIntoTheTitleBar_AndBack()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShellWindowTests.ShowAsync(harness, width: 1200);
            Menu menu = window.FindControl<Menu>("MainMenu")!;
            Control bar = ShellWindowTests.Part<Control>(window, "PART_TitleBar");
            Control page = window.FindControl<Control>("FilesPage")!;
            double pageTop = ShellWindowTests.Top(page, window);

            await harness.SettingsMenu.SetMenuBarPlacementAsync(MenuBarPlacement.InTitleBar);
            await UiWait.SettleAsync();

            Assert.Equal(ShellMenuBarPlacement.InTitleBar, window.MenuBarPlacement);
            Assert.True(bar.IsVisualAncestorOf(menu), "The menu is in the title bar.");
            Assert.True(ShellWindowTests.Top(page, window) < pageTop, "The page has the room of the menu's row.");
            Assert.Equal(MenuBarPlacement.InTitleBar, Written(harness).MenuBarPlacement);

            await harness.SettingsMenu.SetMenuBarPlacementAsync(MenuBarPlacement.BelowTitleBar);
            await UiWait.SettleAsync();

            Assert.False(bar.IsVisualAncestorOf(menu));
            Assert.Equal(pageTop, ShellWindowTests.Top(page, window));
            window.Close();
        });

    [Fact]
    public void InTheTitleBar_TheWholeMenuFits_WhateverTheTitle()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings => settings.MenuBarPlacement = MenuBarPlacement.InTitleBar);
            await harness.Workspace.OpenAsync(harness.Folder.Write($"{new string('n', 180)}.txt", "text\n"));
            MainWindow window = await ShellWindowTests.ShowAsync(harness, width: 1200);
            TextBlock title = ShellWindowTests.Part<TextBlock>(window, "PART_Title");
            MenuItem last = window.FindControl<Menu>("MainMenu")!.Items.OfType<MenuItem>().Last();
            Control buttons = window.FindControl<Control>("ThemeButton")!;

            Assert.True(title.TextLayout.TextLines.Single().HasCollapsed, "The title ends with an ellipsis.");
            Assert.True(last.Bounds.Width > 0);
            Assert.True(
                ShellWindowTests.Left(last, window) + last.Bounds.Width <= ShellWindowTests.Left(buttons, window),
                "The last menu stands before the buttons.");

            // It is the one a press there reaches.
            Point centre = last.TranslatePoint(new Point(last.Bounds.Width / 2, last.Bounds.Height / 2), window)!.Value;
            window.MouseDown(centre, MouseButton.Left);
            window.MouseUp(centre, MouseButton.Left);
            await UiWait.UntilAsync(() => last.IsSubMenuOpen, "the last menu opened");
            last.Close();
            window.Close();
        });

    [Theory]
    [InlineData(NavigationBarSide.Left, Dock.Left)]
    [InlineData(NavigationBarSide.Right, Dock.Right)]
    [InlineData(NavigationBarSide.Top, Dock.Top)]
    [InlineData(NavigationBarSide.Bottom, Dock.Bottom)]
    public void TheNavigationBar_GoesToTheSideAskedFor_AndStillChangesThePage(NavigationBarSide side, Dock placement)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "text\n"));
            MainWindow window = await ShellWindowTests.ShowAsync(harness);
            Control page = window.FindControl<Control>("FilesPage")!;
            Control status = window.FindControl<Control>("MainStatusBar")!;

            await harness.SettingsMenu.SetNavigationBarSideAsync(side);
            await UiWait.SettleAsync();

            NavigationView rail = window.Rail;
            Rect railArea = Area(rail, window);
            Rect pageArea = Area(page, window);
            Assert.Equal(placement, window.NavigationBarPlacement);
            Assert.Equal(side, Written(harness).NavigationBarSide);
            Assert.Equal(44, side is NavigationBarSide.Left or NavigationBarSide.Right ? railArea.Width : railArea.Height, 2.0);
            Assert.True(side switch
            {
                NavigationBarSide.Left => railArea.Right <= pageArea.Left,
                NavigationBarSide.Right => railArea.Left >= pageArea.Right,
                NavigationBarSide.Top => railArea.Bottom <= pageArea.Top,
                _ => railArea.Top >= pageArea.Bottom,
            }, $"The bar is on the {side} of the page.");
            Assert.True(railArea.Bottom <= ShellWindowTests.Top(status, window), "The bar is above the status bar.");

            rail.SelectedItem = harness.Shell.SettingsItem;
            await UiWait.UntilAsync(() => window.SettingsPage?.IsKeyboardFocusWithin == true, "the settings page took the keyboard");
            rail.SelectedItem = harness.Shell.FilesItem;
            await UiWait.UntilAsync(() => page.IsEffectivelyVisible, "the files came back");
            window.Close();
        });

    [Theory]
    [InlineData(NavigationBarDisplay.SmallIcon, NavigationDisplayMode.SmallIconWithTooltip, 44, false)]
    [InlineData(NavigationBarDisplay.SmallIconAndTitle, NavigationDisplayMode.SmallIconWithTitleBeside, 220, true)]
    [InlineData(NavigationBarDisplay.LargeIcon, NavigationDisplayMode.LargeIconWithTooltip, 56, false)]
    [InlineData(NavigationBarDisplay.LargeIconAndTitle, NavigationDisplayMode.LargeIconWithTitleBelow, 90, true)]
    public void TheNavigationBar_DrawsItsEntriesAsAskedFor(NavigationBarDisplay display, NavigationDisplayMode mode, double width, bool titles)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShellWindowTests.ShowAsync(harness);

            await harness.SettingsMenu.SetNavigationBarDisplayAsync(display);
            await UiWait.SettleAsync();

            Assert.Equal(mode, window.Rail.DisplayMode);
            Assert.Equal(width, window.Rail.Bounds.Width);
            Assert.Equal(titles, window.Rail.GetVisualDescendants().OfType<TextBlock>().Any(text => text.IsEffectivelyVisible && (text.Text == "Files")));
            Assert.Equal(display, Written(harness).NavigationBarDisplay);
            window.Close();
        });

    [Fact]
    public void TheTitle_LeavesTheTitleBar_AndStaysTheWindows()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShellWindowTests.ShowAsync(harness);
            TextBlock title = ShellWindowTests.Part<TextBlock>(window, "PART_Title");
            Assert.True(title.IsVisible);

            await harness.SettingsMenu.SetShowWindowTitleAsync(false);
            await UiWait.SettleAsync();

            Assert.False(title.IsVisible);
            Assert.EndsWith("Enigma Text Editor", window.Title, StringComparison.Ordinal);
            Assert.False(Written(harness).ShowWindowTitle);
            window.Close();
        });

    [Fact]
    public void AHiddenStatusBar_ComesBackWhileACommandIsTyped()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "text\n"));
            MainWindow window = await ShellWindowTests.ShowAsync(harness);
            window.GetVisualDescendants().OfType<EditorPaneView>().Single().FocusEditor();
            Control bar = window.FindControl<Control>("MainStatusBar")!;
            Control page = window.FindControl<Control>("FilesPage")!;

            await harness.SettingsMenu.SetShowStatusBarAsync(false);
            await UiWait.SettleAsync();

            Assert.False(bar.IsEffectivelyVisible);
            Assert.Equal(window.Bounds.Height, Area(page, window).Bottom);
            Assert.False(Written(harness).ShowStatusBar);

            window.KeyTextInput(":");
            await UiWait.UntilAsync(() => bar.IsEffectivelyVisible, "the bar came back for the command");
            Assert.Equal(":", window.FindControl<TextBlock>("CommandLine")!.Text);

            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            await UiWait.UntilAsync(() => !bar.IsEffectivelyVisible, "the bar left with the command");

            await harness.SettingsMenu.SetShowStatusBarAsync(true);
            await UiWait.SettleAsync();
            Assert.True(bar.IsEffectivelyVisible);
            window.Close();
        });

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 10)]
    [InlineData(99, AppSettings.MaximumCornerRadius)]
    [InlineData(-5, AppSettings.MinimumCornerRadius)]
    public void TheCorners_TakeTheRadius_WithinItsRange(int asked, int given)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShellWindowTests.ShowAsync(harness);

            await harness.SettingsMenu.SetWindowCornerRadiusAsync(asked);

            Assert.Equal(new CornerRadius(given), window.CornerRadius);
            Assert.Equal(given, Written(harness).WindowCornerRadius);
            window.Close();
        });

    [Fact]
    public void AWindow_StartsAsTheSettingsSay()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new(settings =>
            {
                settings.MenuBarPlacement = MenuBarPlacement.InTitleBar;
                settings.NavigationBarSide = NavigationBarSide.Right;
                settings.NavigationBarDisplay = NavigationBarDisplay.LargeIconAndTitle;
                settings.ShowWindowTitle = false;
                settings.ShowStatusBar = false;
                settings.WindowCornerRadius = 3;
            });
            MainWindow window = await ShellWindowTests.ShowAsync(harness);

            Assert.Equal(ShellMenuBarPlacement.InTitleBar, window.MenuBarPlacement);
            Assert.Equal(Dock.Right, window.NavigationBarPlacement);
            Assert.Equal(NavigationDisplayMode.LargeIconWithTitleBelow, window.Rail.DisplayMode);
            Assert.False(window.IsTitleVisible);
            Assert.False(window.FindControl<Control>("MainStatusBar")!.IsEffectivelyVisible);
            Assert.Equal(new CornerRadius(3), window.CornerRadius);
            window.Close();
        });

    [Fact]
    public void TheShellCard_ShowsTheSettings_ChangesThem_AndFollowsTheReset()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShellWindowTests.ShowAsync(harness);
            harness.Shell.ShowSettings();
            await UiWait.UntilAsync(() => window.SettingsPage?.IsKeyboardFocusWithin == true, "the settings page took the keyboard");
            SettingsPageView page = window.SettingsPage!;
            ComboBox menuBar = page.FindControl<ComboBox>("MenuBarChoice")!;
            ComboBox side = page.FindControl<ComboBox>("NavigationSideChoice")!;
            ComboBox display = page.FindControl<ComboBox>("NavigationDisplayChoice")!;
            ToggleSwitch title = page.FindControl<ToggleSwitch>("WindowTitleSwitch")!;
            ToggleSwitch status = page.FindControl<ToggleSwitch>("StatusBarSwitch")!;
            NumericUpDown corners = page.FindControl<NumericUpDown>("CornerRadiusEditor")!;
            AssertDefaults();

            menuBar.SelectedItem = MenuBarPlacement.InTitleBar;
            side.SelectedItem = NavigationBarSide.Bottom;
            display.SelectedItem = NavigationBarDisplay.LargeIcon;
            title.IsChecked = false;
            status.IsChecked = false;
            corners.Value = 12;
            await UiWait.SettleAsync();

            Assert.Equal(ShellMenuBarPlacement.InTitleBar, window.MenuBarPlacement);
            Assert.Equal(Dock.Bottom, window.NavigationBarPlacement);
            Assert.Equal(NavigationDisplayMode.LargeIconWithTooltip, window.Rail.DisplayMode);
            Assert.False(window.IsTitleVisible);
            Assert.False(window.FindControl<Control>("MainStatusBar")!.IsEffectivelyVisible);
            Assert.Equal(new CornerRadius(12), window.CornerRadius);
            Assert.True(page.IsEffectivelyVisible, "The page stays on screen while the window is laid out again.");

            AppSettings written = Written(harness);
            Assert.Equal(MenuBarPlacement.InTitleBar, written.MenuBarPlacement);
            Assert.Equal(NavigationBarSide.Bottom, written.NavigationBarSide);
            Assert.Equal(NavigationBarDisplay.LargeIcon, written.NavigationBarDisplay);
            Assert.False(written.ShowWindowTitle);
            Assert.False(written.ShowStatusBar);
            Assert.Equal(12, written.WindowCornerRadius);

            await harness.PreferencesPage.ResetCommand.ExecuteAsync(null);
            await UiWait.SettleAsync();
            AssertDefaults();
            Assert.Equal(ShellMenuBarPlacement.BelowTitleBar, window.MenuBarPlacement);
            Assert.Equal(Dock.Left, window.NavigationBarPlacement);
            window.Close();

            void AssertDefaults()
            {
                Assert.Equal(MenuBarPlacement.BelowTitleBar, menuBar.SelectedItem);
                Assert.Equal(NavigationBarSide.Left, side.SelectedItem);
                Assert.Equal(NavigationBarDisplay.SmallIcon, display.SelectedItem);
                Assert.True(title.IsChecked);
                Assert.True(status.IsChecked);
                Assert.Equal(AppSettings.DefaultCornerRadius, corners.Value);
            }
        });

    [Fact]
    public void TheCornersRow_IsThereWhereTheApplicationDrawsTheFrame_WithTheSettingsRange()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShellWindowTests.ShowAsync(harness);
            harness.Shell.ShowSettings();
            await UiWait.UntilAsync(() => window.SettingsPage?.IsKeyboardFocusWithin == true, "the settings page took the keyboard");
            NumericUpDown corners = window.SettingsPage!.FindControl<NumericUpDown>("CornerRadiusEditor")!;

            Assert.Equal(OperatingSystem.IsLinux(), corners.IsEffectivelyVisible);
            Assert.Equal(AppSettings.MinimumCornerRadius, corners.Minimum);
            Assert.Equal(AppSettings.MaximumCornerRadius, corners.Maximum);
            window.Close();
        });

    private static AppSettings Written(EditorHarness harness) => SettingsLoader.Load(harness.Settings.FilePath).Config.Value;

    private static Rect Area(Visual visual, MainWindow window) => new(visual.TranslatePoint(default, window)!.Value, visual.Bounds.Size);
}
