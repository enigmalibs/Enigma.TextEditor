using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Layout;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.ViewModels;

/// <summary>
/// The session from one run of the editor to the next: kept as the window closes, brought back as the next one
/// starts — by the one instance that owns it.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class SessionStartupTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void ASessionKeptAtTheClose_ComesBackAtTheNextStart_BeforeTheFilesNamedOnTheCommandLine()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness before = new();
            await before.Workspace.OpenAsync(before.Folder.Write("a.txt", "a"));
            await before.Workspace.OpenAsync(before.Folder.Write("b.txt", "b"));
            before.Workspace.Split(SplitAxis.Columns, newDocument: false);
            await before.Workspace.OpenAsync(before.Folder.Write("c.txt", "c"));
            string d = before.Folder.Write("d.txt", "d");

            await before.Window.StartAsync(new StartupFiles([], []));
            Assert.True(before.Window.SaveSession());

            // The process ends, and its lock with it.
            before.Session.Dispose();

            using EditorHarness after = new(sessionFolder: before.Folder.Root);
            await after.Window.StartAsync(StartupFiles.Parse([d], before.Folder.Root, File.Exists, Directory.Exists));

            Assert.Equal("a.txt, *b.txt | c.txt, *d.txt", Describe(after.Workspace));
            Assert.Same(after.Workspace.Panes[1], after.Workspace.ActivePane);
        });

    [Fact]
    public void WithNoSession_TheStartIsAsBefore()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();

            await harness.Window.StartAsync(new StartupFiles([], []));

            Assert.Equal("*Untitled-1", Describe(harness.Workspace));
        });

    [Fact]
    public void AnUnusableSessionFile_IsMovedAside_AndTheStartIsAsBefore()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            harness.Folder.Write(AppPaths.SessionFileName, "{ not a session");

            await harness.Window.StartAsync(new StartupFiles([], []));

            Assert.Equal("*Untitled-1", Describe(harness.Workspace));
            Assert.Equal("{ not a session", File.ReadAllText(harness.Folder.PathOf(AppPaths.QuarantinedSessionFileName)));
            Assert.Contains(AppPaths.QuarantinedSessionFileName, harness.StatusLine.Current, StringComparison.Ordinal);
        });

    [Fact]
    public void AnotherInstance_NeitherRestoresNorKeepsTheSessionTheFirstOwns()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness first = new();
            await first.Workspace.OpenAsync(first.Folder.Write("a.txt", "a"));
            await first.Window.StartAsync(new StartupFiles([], []));
            Assert.True(first.Window.SaveSession());
            string kept = File.ReadAllText(first.Folder.PathOf(AppPaths.SessionFileName));

            using EditorHarness second = new(sessionFolder: first.Folder.Root);
            await second.Window.StartAsync(new StartupFiles([], []));
            await second.Workspace.OpenAsync(first.Folder.Write("other.txt", "o"));

            Assert.False(second.Session.IsOwner);
            Assert.Equal("Untitled-1, *other.txt", Describe(second.Workspace));
            Assert.False(second.Window.SaveSession());
            Assert.Equal(kept, File.ReadAllText(first.Folder.PathOf(AppPaths.SessionFileName)));
        });

    [Fact]
    public void AWindowClosedWhileTheSessionComesBack_LeavesItWhole()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness before = new();
            await before.Window.StartAsync(new StartupFiles([], []));
            before.Workspace.NewDocument().Document.Document.Text = "draft";
            Assert.True(before.Window.KeepSessionOnClose());
            before.Session.Dispose();

            using EditorHarness closing = new(sessionFolder: before.Folder.Root);
            Assert.False(closing.Window.KeepSessionOnClose());
            Task starting = closing.Window.StartAsync(new StartupFiles([], []));
            Assert.False(starting.IsCompleted);
            Assert.False(closing.Window.KeepSessionOnClose());
            Assert.False(closing.Window.SaveSession());
            await starting;

            // From here on it is this window's to keep.
            Assert.Contains(closing.Registry.Documents, document => document.Document.Text == "draft");
            Assert.True(closing.Window.KeepSessionOnClose());
        });

    [Fact]
    public void AFileOpenedBeforeTheSessionIsBack_Stays_AndTheSessionIsLeftForTheNextStart()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness before = new();
            await before.Window.StartAsync(new StartupFiles([], []));
            before.Workspace.NewDocument().Document.Document.Text = "draft";
            Assert.True(before.Window.KeepSessionOnClose());
            before.Session.Dispose();

            using EditorHarness faster = new(sessionFolder: before.Folder.Root);
            await faster.Workspace.OpenAsync(faster.Folder.Write("c.txt", "c"));
            await faster.Window.StartAsync(new StartupFiles([], []));

            Assert.Equal("c.txt", Assert.Single(faster.Workspace.ActivePane.Tabs).Document.Title);
            Assert.Contains("not restored", faster.StatusLine.Current, StringComparison.Ordinal);
            Assert.False(faster.Autosave.IsRunning);
            Assert.False(faster.Window.KeepSessionOnClose());
            faster.Session.Dispose();

            using EditorHarness after = new(sessionFolder: before.Folder.Root);
            await after.Window.StartAsync(new StartupFiles([], []));
            Assert.Contains(after.Registry.Documents, document => document.Document.Text == "draft");
        });

    [Fact]
    public void AStartThatFailed_LeavesTheSessionWhole_WhenTheWindowCloses()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness before = new();
            await before.Window.StartAsync(new StartupFiles([], []));
            before.Workspace.NewDocument().Document.Document.Text = "draft";
            Assert.True(before.Window.KeepSessionOnClose());
            before.Session.Dispose();
            string kept = File.ReadAllText(before.Folder.PathOf(AppPaths.SessionFileName));

            // Thrown as the panes come back: it stands for anything a start may stumble on half way.
            using EditorHarness failing = new(sessionFolder: before.Folder.Root);
            failing.Workspace.LayoutChanged += (_, _) => throw new InvalidOperationException("The start failed.");
            await Assert.ThrowsAsync<InvalidOperationException>(() => failing.Window.StartAsync(new StartupFiles([], [])));

            Assert.False(failing.Window.KeepSessionOnClose());
            Assert.False(failing.Window.SaveSession());
            Assert.Equal(kept, File.ReadAllText(before.Folder.PathOf(AppPaths.SessionFileName)));
        });

    [Fact]
    public void ClosingTheWindowWithEverythingSaved_KeepsTheTabsForTheNextStart()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "a"));
            await harness.Workspace.OpenAsync(harness.Folder.Write("b.txt", "b"));
            MainWindow window = new() { DataContext = harness.Window };
            await harness.Window.StartAsync(new StartupFiles([], []));
            window.Show();

            window.Close();
            Dispatcher.UIThread.RunJobs();
            harness.Session.Dispose();

            using EditorHarness next = new(sessionFolder: harness.Folder.Root);
            await next.Window.StartAsync(new StartupFiles([], []));

            Assert.Equal("a.txt, *b.txt", Describe(next.Workspace));
            Assert.Empty(harness.Unsaved.AskedAbout);
        });

    // Each pane, in reading order: its tabs' titles, the showing one starred.
    private static string Describe(WorkspaceViewModel workspace)
        => string.Join(
            " | ",
            workspace.Panes.Select(pane => string.Join(
                ", ",
                pane.Tabs.Select(tab => ReferenceEquals(tab, pane.ActiveTab) ? $"*{tab.Document.Title}" : tab.Document.Title))));
}
