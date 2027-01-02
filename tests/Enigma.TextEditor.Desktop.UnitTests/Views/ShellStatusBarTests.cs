using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// The status bar in the shell's place: where it is, how high its items are, and what gives way when it is short of
/// room.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShellStatusBarTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheBar_IsTheShells_AlongTheWholeBottomOfTheWindow()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MainWindow window = await ShellWindowTests.ShowAsync(harness);
            ShellStatusBar bar = window.FindControl<ShellStatusBar>("MainStatusBar")!;

            Assert.Same(bar, window.StatusBar);
            Assert.Equal(0, ShellWindowTests.Left(bar, window));
            Assert.Equal(window.Bounds.Width, bar.Bounds.Width);
            Assert.Equal(26, bar.Bounds.Height);
            Assert.Equal(window.Bounds.Height, ShellWindowTests.Top(bar, window) + bar.Bounds.Height);
            window.Close();
        });

    [Theory]
    [InlineData("MarkdownToggle")]
    [InlineData("HexToggle")]
    [InlineData("ExplorerToggle")]
    [InlineData("IndentationStatus")]
    [InlineData("EncodingStatus")]
    [InlineData("LanguageStatus")]
    [InlineData("LineEndingStatus")]
    [InlineData("FontSizeStatus")]
    public void AButton_IsAsHighAsTheBar_UnderItsHairline(string name)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# Title\n"));
            MainWindow window = await ShellWindowTests.ShowAsync(harness);
            Button button = window.FindControl<Button>(name)!;

            Assert.Equal(25, button.Bounds.Height);
            Assert.Equal(window.Bounds.Height, ShellWindowTests.Top(button, window) + button.Bounds.Height);
            window.Close();
        });

    [Fact]
    public void ALongMessage_EndsWithAnEllipsis_AndNeverCoversTheItemsOnTheRight()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "text\n"));
            MainWindow window = await ShellWindowTests.ShowAsync(harness, width: 760);
            TextBlock message = window.FindControl<TextBlock>("MessageLine")!;
            TextBlock caret = window.FindControl<TextBlock>("CaretStatus")!;
            double caretLeft = ShellWindowTests.Left(caret, window);

            harness.StatusLine.Show("short");
            await UiWait.SettleAsync();
            Assert.False(message.TextLayout.TextLines.Single().HasCollapsed);

            harness.StatusLine.Show(string.Concat(Enumerable.Repeat("a message that goes on ", 20)));
            await UiWait.SettleAsync();

            Assert.True(message.TextLayout.TextLines.Single().HasCollapsed, "The message is cut with an ellipsis.");
            Assert.True(ShellWindowTests.Left(message, window) + message.Bounds.Width <= caretLeft, "The message stops before the caret's position.");
            Assert.Equal(caretLeft, ShellWindowTests.Left(caret, window));
            window.Close();
        });
}
