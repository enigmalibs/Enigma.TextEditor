using System.Linq;
using System.Threading.Tasks;
using Enigma.TextEditor.Core.Layout;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.ViewModels;

/// <summary>
/// The commands of a tab's context menu (FEATURE-C6A8): closing the others, the ones to the right or all of a pane's
/// tabs, copying a tab's path, and splitting a tab off into a new pane.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class TabMenuTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void CloseOthers_LeavesOnlyThatTab_ShowingIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (EditorPaneViewModel pane, EditorTabViewModel a, EditorTabViewModel b, EditorTabViewModel c) = await ThreeTabsAsync(harness);

            Assert.True(pane.CloseOtherTabsCommand.CanExecute(b));
            await pane.CloseOtherTabsCommand.ExecuteAsync(b);

            Assert.Equal([b], pane.Tabs);
            Assert.Same(b, pane.ActiveTab);
            Assert.DoesNotContain(a.Document, harness.Registry.Documents);
            Assert.DoesNotContain(c.Document, harness.Registry.Documents);
        });

    [Fact]
    public void CloseToTheRight_ClosesTheTabsAfterIt_AndIsNotOfferedForTheLast()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (EditorPaneViewModel pane, EditorTabViewModel a, EditorTabViewModel _, EditorTabViewModel c) = await ThreeTabsAsync(harness);

            Assert.False(pane.CloseTabsToRightCommand.CanExecute(c));
            await pane.CloseTabsToRightCommand.ExecuteAsync(a);

            Assert.Equal([a], pane.Tabs);
        });

    [Fact]
    public void CloseAll_EmptiesTheOnlyPane_AndClosesAPaneOfASplit()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (EditorPaneViewModel pane, EditorTabViewModel a, EditorTabViewModel _, EditorTabViewModel _) = await ThreeTabsAsync(harness);

            await pane.CloseAllTabsCommand.ExecuteAsync(a);

            Assert.Empty(pane.Tabs);
            Assert.Same(pane, Assert.Single(harness.Workspace.Panes));
            Assert.False(pane.CloseAllTabsCommand.CanExecute(null));

            EditorPaneViewModel lower = harness.Workspace.Split(SplitAxis.Rows);
            await lower.CloseAllTabsCommand.ExecuteAsync(lower.ActiveTab);

            Assert.Same(pane, Assert.Single(harness.Workspace.Panes));
        });

    [Fact]
    public void ACancelledQuestion_StopsTheClosing_KeepingTheTabsAfterIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (EditorPaneViewModel pane, EditorTabViewModel a, EditorTabViewModel b, EditorTabViewModel c) = await ThreeTabsAsync(harness);
            b.Document.Document.Insert(0, "changed ");

            // b's question is cancelled; c, after it, is not even reached.
            await pane.CloseOtherTabsCommand.ExecuteAsync(a);

            Assert.Equal(["b.txt"], harness.Unsaved.AskedAbout);
            Assert.Equal([a, b, c], pane.Tabs);
        });

    [Fact]
    public void AnUnsavedTab_IsAskedAbout_AsClosingItByHandWould()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (EditorPaneViewModel pane, EditorTabViewModel a, EditorTabViewModel b, EditorTabViewModel _) = await ThreeTabsAsync(harness);
            b.Document.Document.Insert(0, "changed ");
            harness.Unsaved.Answers.Enqueue(UnsavedChangesChoice.Discard);

            await pane.CloseOtherTabsCommand.ExecuteAsync(a);

            Assert.Equal(["b.txt"], harness.Unsaved.AskedAbout);
            Assert.Equal([a], pane.Tabs);
        });

    [Fact]
    public void CopyPath_CopiesTheTabsFile_AndIsNotOfferedForAnUntitledTab()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("a.txt", "a\n");
            EditorTabViewModel saved = (await harness.Workspace.OpenAsync(path))!;
            EditorTabViewModel untitled = harness.Workspace.NewDocument();
            EditorPaneViewModel pane = harness.Workspace.ActivePane;

            Assert.False(pane.CopyPathCommand.CanExecute(untitled));
            Assert.True(pane.CopyPathCommand.CanExecute(saved));
            await pane.CopyPathCommand.ExecuteAsync(saved);

            Assert.Equal([path], harness.Clipboard.Texts);
            Assert.Equal($"Copied {path}", harness.StatusLine.Current);
            Assert.Same(untitled, pane.ActiveTab);
        });

    [Theory]
    [InlineData(FocusDirection.Right)]
    [InlineData(FocusDirection.Down)]
    public void SplitRightOrDown_MovesTheTabIntoANewPaneOnThatSide(FocusDirection side)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (EditorPaneViewModel pane, EditorTabViewModel a, EditorTabViewModel b, EditorTabViewModel c) = await ThreeTabsAsync(harness);

            (side == FocusDirection.Right ? pane.SplitTabRightCommand : pane.SplitTabDownCommand).Execute(a);

            EditorPaneViewModel created = Assert.Single(harness.Workspace.Panes, candidate => !ReferenceEquals(candidate, pane));
            Assert.Equal([pane, created], harness.Workspace.Panes);
            Assert.Equal([a], created.Tabs);
            Assert.Equal([b, c], pane.Tabs);
            Assert.Same(created, harness.Workspace.ActivePane);
            Assert.Equal(
                side == FocusDirection.Right ? SplitAxis.Columns : SplitAxis.Rows,
                Assert.IsType<SplitNode>(harness.Workspace.Layout.Root).Axis);
        });

    [Fact]
    public void ThePanesOnlyTab_CannotBeSplitOff()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            EditorTabViewModel only = (await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "a\n")))!;
            EditorPaneViewModel pane = harness.Workspace.ActivePane;

            Assert.False(pane.SplitTabRightCommand.CanExecute(only));
            Assert.False(pane.SplitTabDownCommand.CanExecute(only));
            pane.SplitTabRightCommand.Execute(only);

            Assert.Same(pane, Assert.Single(harness.Workspace.Panes));
        });

    [Fact]
    public void ATabOfAnotherPane_IsOfferedNothingButClose()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (EditorPaneViewModel pane, EditorTabViewModel a, EditorTabViewModel _, EditorTabViewModel _) = await ThreeTabsAsync(harness);
            EditorPaneViewModel other = harness.Workspace.Split(SplitAxis.Columns);

            Assert.False(other.CloseOtherTabsCommand.CanExecute(a));
            Assert.False(other.CloseTabsToRightCommand.CanExecute(a));
            Assert.False(other.SplitTabRightCommand.CanExecute(a));
            Assert.Equal(3, pane.Tabs.Count);
        });

    [Fact]
    public void RefreshTabCommands_HasEveryItemAskAgain()
        => fixture.Run(() =>
        {
            using EditorHarness harness = new();
            EditorPaneViewModel pane = harness.Workspace.ActivePane;
            int raised = 0;
            pane.CopyPathCommand.CanExecuteChanged += (_, _) => raised++;
            pane.SplitTabDownCommand.CanExecuteChanged += (_, _) => raised++;
            pane.CloseTabCommand.CanExecuteChanged += (_, _) => raised++;

            pane.RefreshTabCommands();

            Assert.Equal(3, raised);
        });

    private static async Task<(EditorPaneViewModel Pane, EditorTabViewModel A, EditorTabViewModel B, EditorTabViewModel C)> ThreeTabsAsync(EditorHarness harness)
    {
        EditorTabViewModel a = (await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "a\n")))!;
        EditorTabViewModel b = (await harness.Workspace.OpenAsync(harness.Folder.Write("b.txt", "b\n")))!;
        EditorTabViewModel c = (await harness.Workspace.OpenAsync(harness.Folder.Write("c.txt", "c\n")))!;
        EditorPaneViewModel pane = harness.Workspace.ActivePane;
        Assert.Equal([a, b, c], pane.Tabs.ToList());

        return (pane, a, b, c);
    }
}
