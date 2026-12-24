using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Services;

/// <summary>
/// The open files followed on the disk: real files, written behind the editor's back as another program writes them.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class DiskChangeWatcherTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void AFileAppendedTo_IsShownAsItIs()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");

            // Held open by its writer, as a log is.
            using FileStream writer = new(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            writer.Write("two\n"u8);
            writer.Flush();
            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal("one\ntwo\n", document.Document.Text);
            Assert.False(document.IsDirty);
            Assert.Equal(DocumentFile.Stamp(path), document.DiskStamp);
            Assert.Null(harness.StatusLine.Current);
        });

    [Fact]
    public void AFileNobodyWrote_IsNotReadAgain()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, _) = await OpenAsync(harness, "one\n");
            int refreshes = 0;
            document.Refreshed += (_, _) => refreshes++;

            await harness.DiskChanges.CheckNowAsync();
            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal(0, refreshes);
        });

    [Fact]
    public void AFileRewrittenAtTheSameLength_IsShownAsItIs()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");

            File.WriteAllText(path, "two\n");
            File.SetLastWriteTimeUtc(path, File.GetLastWriteTimeUtc(path).AddSeconds(2));
            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal("two\n", document.Document.Text);
        });

    [Fact]
    public void AFileCutShort_IsShownAsItIs()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\ntwo\nthree\n");

            File.WriteAllText(path, "one\n");
            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal("one\n", document.Document.Text);
        });

    [Fact]
    public void UnsavedChanges_AreKept_AndTheStatusLineSaysSoOnce()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");
            document.Document.Insert(0, "mine ");

            File.AppendAllText(path, "two\n");
            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal("mine one\n", document.Document.Text);
            Assert.True(document.IsDirty);
            Assert.True(document.IsChangedOnDisk);
            Assert.Contains("app.log changed on disk", harness.StatusLine.Current, StringComparison.Ordinal);

            // It goes on growing, and the message is not said again.
            harness.StatusLine.Show(null);
            File.AppendAllText(path, "three\n");
            await harness.DiskChanges.CheckNowAsync();
            Assert.Null(harness.StatusLine.Current);
        });

    [Fact]
    public void ABufferUndoneBackToItsFile_TakesWhatWasWrittenMeanwhile()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");
            document.Document.Insert(0, "mine ");
            File.AppendAllText(path, "two\n");
            await harness.DiskChanges.CheckNowAsync();
            Assert.True(document.IsChangedOnDisk);

            document.Document.UndoStack.Undo();
            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal("one\ntwo\n", document.Document.Text);
            Assert.False(document.IsChangedOnDisk);
            Assert.False(document.IsDirty);
        });

    [Fact]
    public void ADeletedFile_LeavesItsBuffer_WhichFollowsItAgainWhenItComesBack()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");

            File.Delete(path);
            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal("one\n", document.Document.Text);
            Assert.False(document.IsDirty);
            Assert.Empty(harness.Messages.Errors);
            Assert.Null(harness.StatusLine.Current);

            File.WriteAllText(path, "a new log\n");
            await harness.DiskChanges.CheckNowAsync();
            Assert.Equal("a new log\n", document.Document.Text);
        });

    [Fact]
    public void TheEditorsOwnSave_IsNotAChange()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, _) = await OpenAsync(harness, "one\n");
            document.Document.Insert(0, "mine ");
            int refreshes = 0;
            document.Refreshed += (_, _) => refreshes++;

            Assert.True(await harness.Workspace.SaveAsync(document));
            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal(0, refreshes);
            Assert.True(document.Document.UndoStack.CanUndo);
            Assert.False(document.IsChangedOnDisk);
            Assert.Null(harness.StatusLine.Current);
        });

    [Fact]
    public void AFileBeingSaved_IsNotLookedAt_UntilTheSaveIsDone()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");
            document.Document.Insert(0, "mine ");

            document.BeginWrite();
            File.WriteAllText(path, "mine o");
            await harness.DiskChanges.CheckNowAsync();
            Assert.False(document.IsChangedOnDisk);
            Assert.Null(harness.StatusLine.Current);

            document.EndWrite();
            await harness.DiskChanges.CheckNowAsync();
            Assert.True(document.IsChangedOnDisk);
        });

    [Fact]
    public void ASaveThatLandsWhileTheFileIsLookedAt_IsNotAChange()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");
            document.Document.Insert(0, "mine ");
            File.WriteAllText(path, document.Document.Text);

            // The look began with the stamp from before the save; its answer comes back after the save is recorded.
            Task check = harness.DiskChanges.CheckNowAsync();
            document.MarkSaved(path, document.Document.Version, document.Format, DocumentFile.Stamp(path));
            await check;

            Assert.False(document.IsChangedOnDisk);
            Assert.Null(harness.StatusLine.Current);
            Assert.True(document.Document.UndoStack.CanUndo);
        });

    [Fact]
    public void TypingWhileTheFileIsRead_KeepsWhatWasTyped()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");
            File.AppendAllText(path, "two\n");

            Task check = harness.DiskChanges.CheckNowAsync();
            document.Document.Insert(0, "mine ");
            await check;

            Assert.Equal("mine one\n", document.Document.Text);
            Assert.True(document.IsChangedOnDisk);
        });

    [Fact]
    public void TypingAndUndoingWhileTheFileIsRead_LeavesTheChangeToTheNextLook()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");
            File.AppendAllText(path, "two\n");

            Task check = harness.DiskChanges.CheckNowAsync();
            document.Document.Insert(0, "mine ");
            document.Document.UndoStack.Undo();
            await check;
            Assert.Equal("one\n", document.Document.Text);

            await harness.DiskChanges.CheckNowAsync();
            Assert.Equal("one\ntwo\n", document.Document.Text);
        });

    [Fact]
    public void AFileStillBeingLookedAt_IsNotLookedAtTwice()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");
            int refreshes = 0;
            document.Refreshed += (_, _) => refreshes++;
            File.AppendAllText(path, "two\n");

            await Task.WhenAll(harness.DiskChanges.CheckNowAsync(), harness.DiskChanges.CheckNowAsync());

            Assert.Equal(1, refreshes);
            Assert.Equal("one\ntwo\n", document.Document.Text);
        });

    [Fact]
    public void AFileGrownTooLarge_LeavesItsBuffer_AndIsSaidOnce_ThenFollowedAgain()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");

            using (FileStream stream = new(path, FileMode.Open, FileAccess.Write))
            {
                stream.SetLength(DocumentFile.MaximumBytes + 1);
            }

            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal("one\n", document.Document.Text);
            Assert.False(document.IsDirty);
            Assert.Contains("app.log changed on disk and could not be read again", harness.StatusLine.Current, StringComparison.Ordinal);
            Assert.Empty(harness.Messages.Errors);
            Assert.Single(harness.DiskChangesLog.Entries, entry => entry.Level == LogLevel.Warning);

            harness.StatusLine.Show(null);
            await harness.DiskChanges.CheckNowAsync();
            Assert.Null(harness.StatusLine.Current);
            Assert.Single(harness.DiskChangesLog.Entries, entry => entry.Level == LogLevel.Warning);

            File.WriteAllText(path, "small again\n");
            await harness.DiskChanges.CheckNowAsync();
            Assert.Equal("small again\n", document.Document.Text);
        });

    [Fact]
    public void TheEncodingTheUserReopenedItIn_IsKept()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "caf");
            Assert.True(await harness.Documents.ReopenWithEncodingAsync(document, TextEncodings.Windows1252));

            using (FileStream stream = new(path, FileMode.Append))
            {
                stream.WriteByte(0xE9);
            }

            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal("café", document.Document.Text);
            Assert.Equal(TextEncodings.Windows1252, document.Encoding);
        });

    [Fact]
    public void AFileThatDidNotExistYet_IsShownOnceItIsWritten()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.PathOf("later.log");
            DocumentViewModel document = harness.Documents.CreateForMissingFile(path);

            await harness.DiskChanges.CheckNowAsync();
            Assert.Equal(string.Empty, document.Document.Text);

            File.WriteAllText(path, "here\r\n");
            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal("here\n", document.Document.Text);
            Assert.Equal(LineEndingStyle.CrLf, document.Format.LineEndings);
        });

    [Fact]
    public void HexTabsAndUntitledBuffers_AreLeftAlone()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("a.bin", new byte[] { 1, 2, 3 });
            DocumentViewModel hex = (await harness.Documents.OpenHexAsync(path))!;
            DocumentViewModel untitled = harness.Documents.CreateUntitled();
            untitled.Document.Text = "typed";

            File.AppendAllText(path, "more");
            await harness.DiskChanges.CheckNowAsync();

            Assert.Equal(string.Empty, hex.Document.Text);
            Assert.False(hex.IsChangedOnDisk);
            Assert.Equal("typed", untitled.Document.Text);
            Assert.Null(harness.StatusLine.Current);
        });

    [Fact]
    public void TheClock_LooksAtTheFiles_UntilItIsStopped()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");
            harness.DiskChanges.Start();
            Assert.True(harness.DiskChanges.IsRunning);

            File.AppendAllText(path, "two\n");
            harness.Clock.Advance(DiskChangeWatcher.Interval);
            await UiWait.UntilAsync(() => document.Document.Text == "one\ntwo\n", "the change was taken");

            harness.DiskChanges.Stop();
            Assert.False(harness.DiskChanges.IsRunning);
            File.AppendAllText(path, "three\n");
            harness.Clock.Advance(DiskChangeWatcher.Interval);
            await UiWait.SettleAsync();
            await harness.DiskChanges.CheckNowAsync();
            Assert.Equal("one\ntwo\n", document.Document.Text);

            // Stopped for good.
            harness.DiskChanges.Start();
            Assert.False(harness.DiskChanges.IsRunning);
        });

    [Fact]
    public void AStopWhileTheFileIsRead_AppliesNothing()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            (DocumentViewModel document, string path) = await OpenAsync(harness, "one\n");
            File.AppendAllText(path, "two\n");

            Task check = harness.DiskChanges.CheckNowAsync();
            harness.DiskChanges.Stop();
            await check;

            Assert.Equal("one\n", document.Document.Text);
        });

    [Fact]
    public void TheFilesAreFollowed_FromTheStart_UntilTheWindowCloses()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            Assert.False(harness.DiskChanges.IsRunning);

            await harness.Lifecycle.StartAsync(new StartupFiles([], []));
            Assert.True(harness.DiskChanges.IsRunning);

            harness.Lifecycle.WindowClosed();
            Assert.False(harness.DiskChanges.IsRunning);
        });

    private static async Task<(DocumentViewModel Document, string Path)> OpenAsync(EditorHarness harness, string text)
    {
        string path = harness.Folder.Write("app.log", text);

        return ((await harness.Documents.OpenAsync(path))!, path);
    }
}
