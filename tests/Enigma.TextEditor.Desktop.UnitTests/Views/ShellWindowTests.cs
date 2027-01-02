using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// What the window makes of the library's shell: its title bar, and the places it gives the menu, the page and the
/// hosts.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShellWindowTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheTitleBar_ShowsTheIconThenTheTitle_WhichFollowsTheDocument()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "text\n"));
            MainWindow window = await ShowAsync(harness);
            Control bar = Part<Control>(window, "PART_TitleBar");
            TextBlock title = Part<TextBlock>(window, "PART_Title");
            Image icon = window.FindControl<Image>("TitleIcon")!;

            Assert.Equal(new Size(20, 20), icon.Bounds.Size);
            Assert.Equal(new PixelSize(40, 40), Assert.IsType<Bitmap>(icon.Source).PixelSize);
            Assert.True(bar.IsVisualAncestorOf(icon), "The icon is in the title bar.");
            Assert.True(Left(icon, window) < Left(title, window), "The icon comes before the title.");
            Assert.True(Left(title, window) < 100, "The title is on the left.");
            Assert.Equal("a.txt — Enigma Text Editor", title.Text);

            harness.Workspace.ActiveDocument!.Document.Insert(0, "x");
            await UiWait.UntilAsync(() => title.Text == "a.txt • — Enigma Text Editor", "the title says that the document changed");

            Assert.Equal(window.Title, title.Text);
            window.Close();
        });

    [Fact]
    public void TheMenu_IsBelowTheTitleBar_AndAboveThePage()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShowAsync(harness);
            Control bar = Part<Control>(window, "PART_TitleBar");
            Menu menu = window.FindControl<Menu>("MainMenu")!;
            Control page = window.FindControl<Control>("FilesPage")!;

            Assert.Same(menu, window.MenuBar);
            Assert.Equal(ShellMenuBarPlacement.BelowTitleBar, window.MenuBarPlacement);
            Assert.True(Top(menu, window) >= Top(bar, window) + bar.Bounds.Height, "The menu is under the title bar.");
            Assert.True(Top(page, window) >= Top(menu, window) + menu.Bounds.Height, "The page is under the menu.");
            window.Close();
        });

    [Fact]
    public void AltAndTheLetterOfAMenu_OpenIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShowAsync(harness);
            MenuItem file = window.FindControl<Menu>("MainMenu")!.Items.OfType<MenuItem>().First();

            window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
            window.KeyPress(Key.F, RawInputModifiers.Alt, PhysicalKey.F, "f");
            await UiWait.UntilAsync(() => file.IsSubMenuOpen, "Alt+F opened the File menu");

            Assert.True(file.IsSubMenuOpen);
            file.Close();
            window.Close();
        });

    [Fact]
    public void TheShellsRightPanel_IsNotUsed_AndTheTitleBarHasNoButtonForIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# Title\n"));
            MainWindow window = await ShowAsync(harness);

            // The editor's own panel, on the files page.
            harness.Workspace.SidePanel.ToggleMarkdownCommand.Execute(null);
            await UiWait.UntilAsync(() => window.FindControl<Control>("SidePanel")!.IsEffectivelyVisible, "the preview is shown");

            Assert.Null(window.RightPanel);
            Assert.False(window.IsRightPanelOpen);
            Assert.False(Part<Button>(window, "PART_RightPanelToggleButton").IsVisible);
            Assert.False(Part<Control>(window, "PART_RightPanel").IsVisible);
            window.Close();
        });

    [Fact]
    public void TheDialogHost_KeepsTheEditorsSizes_AndTabInsideTheDialog()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShowAsync(harness);

            Assert.Equal(KeyboardNavigationMode.Cycle, KeyboardNavigation.GetTabNavigation(window.DialogHost));
            Assert.Equal(360, window.DialogHost.DialogMinWidth);
            Assert.Equal(860, window.DialogHost.DialogMaxWidth);
            Assert.Equal(640, window.DialogHost.DialogMaxHeight);
            window.Close();
        });

    [Fact]
    public void TheTitleBarsButtons_AreOnItsRight_BeforeTheWindowsOwn()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShowAsync(harness);
            Control bar = Part<Control>(window, "PART_TitleBar");
            ShellTitleBarButton[] buttons = [.. Names.Select(name => window.FindControl<ShellTitleBarButton>(name)!)];

            Assert.All(buttons, button =>
            {
                Assert.True(bar.IsVisualAncestorOf(button), $"{button.Name} is in the title bar.");
                Assert.True(button.Bounds.Height > 40, $"{button.Name} is as high as the bar.");
                Assert.False(button.Focusable);
                Assert.False(string.IsNullOrEmpty(ToolTip.GetTip(button) as string), $"{button.Name} says what it does.");
                Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(button)), $"{button.Name} has a name.");
            });
            Assert.True(Left(buttons[0], window) > window.Bounds.Width / 2, "The buttons are on the right.");
            Assert.True(Left(buttons[0], window) < Left(buttons[1], window));
            Assert.True(Left(buttons[1], window) < Left(buttons[2], window));
            Assert.True(Left(buttons[2], window) < Left(Part<Button>(window, "PART_MinimizeButton"), window));
            window.Close();
        });

    [Fact]
    public void TheThemeButton_SwitchesToTheOtherTheme_AndShowsWhichItWillBe()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "text\n"));
            harness.Theme.SystemIsDark = true;
            MainWindow window = await ShowAsync(harness);
            EditorPaneView pane = window.GetVisualDescendants().OfType<EditorPaneView>().Single();
            pane.FocusEditor();
            ShellTitleBarButton button = window.FindControl<ShellTitleBarButton>("ThemeButton")!;

            Assert.Equal(AppTheme.System, harness.Settings.Value.Theme);
            Assert.Equal(PhosphorIcon.Sun, ShownIcon(button));
            Assert.Equal("Switch to the light theme", ToolTip.GetTip(button));

            Click(window, button);
            await UiWait.UntilAsync(() => harness.Settings.Value.Theme == AppTheme.Light, "the button asked for the light theme");

            Assert.Equal([AppTheme.Light], harness.Theme.Applied);
            Assert.Equal(PhosphorIcon.Moon, ShownIcon(button));
            Assert.Equal("Switch to the dark theme", ToolTip.GetTip(button));
            Assert.Equal("Switch to the dark theme", AutomationProperties.GetName(button));
            Assert.True(harness.SettingsMenu.ThemeChoices.Choice("Light").IsCurrent, "The menu shows the theme.");
            Assert.True(pane.EditorControl.TextArea.IsKeyboardFocusWithin, "The keyboard stays in the text.");

            Click(window, button);
            await UiWait.UntilAsync(() => harness.Settings.Value.Theme == AppTheme.Dark, "the button asked for the dark theme");
            Assert.Equal(PhosphorIcon.Sun, ShownIcon(button));
            window.Close();
        });

    [Fact]
    public void TheAboutButton_OpensTheAboutDialog_AndTheSettingsButtonTheSettings()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "text\n"));
            MainWindow window = await ShowAsync(harness);

            Click(window, window.FindControl<ShellTitleBarButton>("AboutButton")!);
            await UiWait.UntilAsync(() => harness.About.Shown == 1, "the About dialog was asked for");
            Assert.True(harness.Shell.IsFilesPage);

            Click(window, window.FindControl<ShellTitleBarButton>("SettingsButton")!);
            await UiWait.UntilAsync(() => window.SettingsPage?.IsKeyboardFocusWithin == true, "the settings page took the keyboard");
            Assert.True(harness.Shell.IsSettingsPage);

            // A second click stays there.
            Click(window, window.FindControl<ShellTitleBarButton>("SettingsButton")!);
            await UiWait.SettleAsync();
            Assert.True(harness.Shell.IsSettingsPage);
            window.Close();
        });

    [Fact]
    public void TheCorners_HaveASmallRadius()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShowAsync(harness);

            Assert.Equal(new CornerRadius(6), window.CornerRadius);
            window.Close();
        });

    private static readonly string[] Names = ["ThemeButton", "AboutButton", "SettingsButton"];

    private static PhosphorIcon ShownIcon(Control button)
        => button.GetVisualDescendants().OfType<Icon>().Single(icon => icon.IsEffectivelyVisible).Kind;

    private static void Click(MainWindow window, Control control)
    {
        Point centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    internal static async Task<MainWindow> ShowAsync(EditorHarness harness, double width = 1000, double height = 700)
    {
        MainWindow window = new() { DataContext = harness.Window, Width = width, Height = height };
        window.Show();
        await UiWait.SettleAsync();

        return window;
    }

    internal static TPart Part<TPart>(MainWindow window, string name)
        where TPart : Control
        => window.GetVisualDescendants().OfType<TPart>().Single(part => (part.Name == name) && ReferenceEquals(part.TemplatedParent, window));

    internal static double Left(Visual visual, MainWindow window) => visual.TranslatePoint(default, window)!.Value.X;

    internal static double Top(Visual visual, MainWindow window) => visual.TranslatePoint(default, window)!.Value.Y;
}
