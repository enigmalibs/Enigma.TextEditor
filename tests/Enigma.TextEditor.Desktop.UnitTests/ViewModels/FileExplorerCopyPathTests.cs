using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.ViewModels;

/// <summary>
/// The explorer's <em>Copy Path</em> and <em>Copy Relative Path</em> (FEATURE-C6A8): what each copies for a file, a folder
/// and the folder shown, when each is offered, and what the status line says.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class FileExplorerCopyPathTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void WithNoFolderOpen_NeitherIsOffered()
        => fixture.Run(() =>
        {
            using EditorHarness harness = new();

            Assert.False(harness.Explorer.CopyPathCommand.CanExecute(null));
            Assert.False(harness.Explorer.CopyRelativePathCommand.CanExecute(null));
        });

    [Fact]
    public void CopyPath_OfAFile_PutsItsFullPathOnTheClipboard_AndSaysSo()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string project = await OpenProjectAsync(harness);
            harness.Explorer.SelectedNode = Row(harness, "readme.txt");

            Assert.True(harness.Explorer.CopyPathCommand.CanExecute(null));
            await harness.Explorer.CopyPathCommand.ExecuteAsync(null);

            string expected = Path.Combine(project, "readme.txt");
            Assert.Equal([expected], harness.Clipboard.Texts);
            Assert.Equal($"Copied {expected}", harness.StatusLine.Current);
        });

    [Fact]
    public void CopyPath_OfAFolder_PutsTheFoldersPathOnTheClipboard()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string project = await OpenProjectAsync(harness);
            harness.Explorer.SelectedNode = Row(harness, "docs");

            await harness.Explorer.CopyPathCommand.ExecuteAsync(null);

            Assert.Equal(Path.Combine(project, "docs"), harness.Clipboard.Text);
        });

    [Fact]
    public void WithNothingSelected_CopyPath_CopiesTheFolderShown_AndTheRelativePathIsNotOffered()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string project = await OpenProjectAsync(harness);
            harness.Explorer.SelectedNode = null;

            Assert.True(harness.Explorer.CopyPathCommand.CanExecute(null));
            Assert.False(harness.Explorer.CopyRelativePathCommand.CanExecute(null));
            await harness.Explorer.CopyPathCommand.ExecuteAsync(null);

            Assert.Equal(project, harness.Clipboard.Text);
        });

    [Fact]
    public void CopyRelativePath_OfANestedFile_IsItsPathFromTheFolderShown()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await OpenProjectAsync(harness);
            FileTreeNodeViewModel docs = Row(harness, "docs");
            docs.IsExpanded = true;
            await UiWait.UntilAsync(() => docs.Children.Any(row => row.Name == "guide.md"), "the folder below was listed");
            harness.Explorer.SelectedNode = docs.Children.Single(row => row.Name == "guide.md");

            Assert.True(harness.Explorer.CopyRelativePathCommand.CanExecute(null));
            await harness.Explorer.CopyRelativePathCommand.ExecuteAsync(null);

            string expected = Path.Combine("docs", "guide.md");
            Assert.Equal(expected, harness.Clipboard.Text);
            Assert.Equal($"Copied {expected}", harness.StatusLine.Current);
        });

    [Fact]
    public void ARowAboutAFolder_OffersNeither()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await OpenProjectAsync(harness);

            // A folder not listed yet holds one row saying so.
            harness.Explorer.SelectedNode = Row(harness, "docs").Children.Single(row => row.IsInformational);

            Assert.False(harness.Explorer.CopyPathCommand.CanExecute(null));
            Assert.False(harness.Explorer.CopyRelativePathCommand.CanExecute(null));
        });

    [Fact]
    public void ASelectionChange_TellsTheMenuWhatIsOffered()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await OpenProjectAsync(harness);
            int raised = 0;
            harness.Explorer.CopyRelativePathCommand.CanExecuteChanged += (_, _) => raised++;

            harness.Explorer.SelectedNode = Row(harness, "readme.txt");

            Assert.True(raised > 0);
        });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AClipboardThatRefuses_IsReportedOnTheStatusLine_AndNothingIsCopied(bool platformFailure)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await OpenProjectAsync(harness);
            harness.Explorer.SelectedNode = Row(harness, "readme.txt");
            harness.Clipboard.Throws = platformFailure
                ? new ExternalException("The clipboard is held by another program.")
                : new InvalidOperationException("No clipboard yet.");

            await harness.Explorer.CopyPathCommand.ExecuteAsync(null);

            Assert.Empty(harness.Clipboard.Texts);
            Assert.StartsWith("The path could not be copied: ", harness.StatusLine.Current, StringComparison.Ordinal);
            Assert.Empty(harness.Messages.Errors);
        });

    private static async Task<string> OpenProjectAsync(EditorHarness harness)
    {
        harness.Folder.Write(Path.Combine("project", "readme.txt"), "read me\n");
        harness.Folder.Write(Path.Combine("project", "docs", "guide.md"), "# Guide\n");
        string project = harness.Folder.PathOf("project");

        await harness.Explorer.OpenFolderAsync(project);

        return project;
    }

    private static FileTreeNodeViewModel Row(EditorHarness harness, string name)
        => harness.Explorer.Roots.Single(row => row.Name == name);
}
