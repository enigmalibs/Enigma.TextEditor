using System.Collections.Generic;
using System.Linq;
using Enigma.TextEditor.Core.Layout;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.ViewModels;

/// <summary>
/// The right panel: what opens, hides and closes it, and which document it is about.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class SidePanelViewModelTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void ItIsClosed_UntilItIsOpened()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# A"));

            Assert.Equal(SidePanelContent.None, harness.SidePanel.Content);
            Assert.False(harness.SidePanel.IsShown);
            Assert.False(harness.SidePanel.IsMarkdownShown);
            Assert.False(harness.SidePanel.HideCommand.CanExecute(null));
            Assert.False(harness.SidePanel.CloseCommand.CanExecute(null));
            Assert.True(harness.SidePanel.ToggleMarkdownCommand.CanExecute(null));
        });

    [Fact]
    public void Hidden_ItKeepsItsView_AndClosed_ItLetsGoOfIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            SidePanelViewModel panel = harness.SidePanel;
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# A"));

            panel.ToggleMarkdownCommand.Execute(null);
            await UiWait.UntilAsync(() => panel.Markdown.Blocks.Count == 1);
            MarkdownBlockViewModel block = panel.Markdown.Blocks[0];
            Assert.True(panel.IsMarkdownShown);
            Assert.Equal("Markdown Preview", panel.Title);

            panel.HideCommand.Execute(null);
            Assert.False(panel.IsShown);
            Assert.False(panel.IsMarkdownShown);
            Assert.Equal(SidePanelContent.Markdown, panel.Content);
            Assert.Same(block, panel.Markdown.Blocks[0]);

            panel.ToggleMarkdownCommand.Execute(null);
            await UiWait.SettleAsync();
            Assert.True(panel.IsMarkdownShown);
            Assert.Same(block, panel.Markdown.Blocks[0]);

            panel.CloseCommand.Execute(null);
            Assert.Equal(SidePanelContent.None, panel.Content);
            Assert.False(panel.IsShown);
            Assert.Empty(panel.Markdown.Blocks);
            Assert.False(panel.CloseCommand.CanExecute(null));
        });

    [Fact]
    public void TheToggle_AndTheCommand_AreOneSwitch_AndSaySo()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            SidePanelViewModel panel = harness.SidePanel;
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "# A"));
            List<bool> states = [];
            panel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SidePanelViewModel.IsMarkdownShown))
                {
                    states.Add(panel.IsMarkdownShown);
                }
            };

            panel.IsMarkdownShown = true;
            panel.ToggleMarkdownCommand.Execute(null);
            panel.ToggleMarkdownCommand.Execute(null);
            panel.IsMarkdownShown = false;
            panel.IsMarkdownShown = false;

            Assert.Equal([true, false, true, false], states);
        });

    [Fact]
    public void ItFollowsTheActiveTab_AndTheActivePane()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MarkdownPreviewViewModel preview = harness.SidePanel.Markdown;
            EditorTabViewModel first = (await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "first")))!;
            await harness.Workspace.OpenAsync(harness.Folder.Write("b.md", "second"));
            harness.SidePanel.IsMarkdownShown = true;
            await ShowsAsync("second");

            harness.Workspace.ActivePane.ActiveTab = first;
            await ShowsAsync("first");

            harness.Workspace.Split(SplitAxis.Columns);
            await UiWait.UntilAsync(() => preview.Message == "There is nothing to preview yet.");
            await harness.Workspace.OpenAsync(harness.Folder.Write("c.md", "third"));
            await ShowsAsync("third");

            harness.Workspace.FocusNextPaneCommand.Execute(null);
            await ShowsAsync("first");

            async System.Threading.Tasks.Task ShowsAsync(string text)
                => await UiWait.UntilAsync(() => preview.Blocks.Select(block => block.Block.Source).SequenceEqual([text]), $"the preview showed {text}");
        });

    [Fact]
    public void ATabItCannotShow_LeavesItOpen_AndItsToggleUsable()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            SidePanelViewModel panel = harness.SidePanel;
            EditorTabViewModel markdown = (await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "text")))!;
            panel.IsMarkdownShown = true;

            await harness.Workspace.OpenAsync(harness.Folder.Write("a.cs", "class A;"));
            Assert.True(panel.IsMarkdownShown);
            Assert.Contains("C#", panel.Markdown.Message);
            Assert.True(panel.CanToggleMarkdown);

            // Put away, it is not offered again for this tab, and is for the other.
            panel.ToggleMarkdownCommand.Execute(null);
            Assert.False(panel.CanToggleMarkdown);
            Assert.False(panel.ToggleMarkdownCommand.CanExecute(null));
            harness.Workspace.ActivePane.ActiveTab = markdown;
            Assert.True(panel.ToggleMarkdownCommand.CanExecute(null));
        });

    [Fact]
    public void WhatCanBeShown_FollowsTheLanguage_AndTheLastTabClosing()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            SidePanelViewModel panel = harness.SidePanel;
            Assert.False(panel.CanToggleMarkdown);

            EditorTabViewModel tab = harness.Workspace.NewDocument();
            Assert.True(panel.CanToggleMarkdown);

            tab.Document.ChooseLanguage(harness.Languages.Find("json")!);
            Assert.False(panel.ToggleMarkdownCommand.CanExecute(null));
            tab.Document.ChooseLanguage(harness.Languages.Find("markdown")!);
            Assert.True(panel.ToggleMarkdownCommand.CanExecute(null));

            await harness.Workspace.CloseTabCommand.ExecuteAsync(null);
            Assert.False(panel.ToggleMarkdownCommand.CanExecute(null));
            Assert.Null(panel.Markdown.Document);
        });
}
