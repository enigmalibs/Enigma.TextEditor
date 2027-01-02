using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Shell;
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
    public void TheCorners_HaveASmallRadius()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShowAsync(harness);

            Assert.Equal(new CornerRadius(6), window.CornerRadius);
            window.Close();
        });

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
