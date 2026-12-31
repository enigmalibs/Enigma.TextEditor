using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Sessions;
using Enigma.TextEditor.Core.Vim;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Services;

/// <summary>
/// Opening and saving through the real file layer, with the pickers and messages scripted. Run on the
/// headless UI thread: a buffer belongs to the thread that built it, and the service resumes on the
/// thread that called it.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class DocumentServiceTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void Opening_ReadsTheFileAndDetectsItsIndentation()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("code.txt", "a:\n  b: 1\n  c:\n    d: 2\n");

            DocumentViewModel? document = await harness.Documents.OpenAsync(path);

            Assert.NotNull(document);
            Assert.Equal("a:\n  b: 1\n  c:\n    d: 2\n", document.Document.Text);
            Assert.Equal(Indentation.Spaces(2), document.Indentation);
            Assert.Equal("code.txt", document.Title);
        });

    [Fact]
    public void OpeningTheSameFileTwice_GivesTheSameBuffer()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("once.txt", "x");

            DocumentViewModel? first = await harness.Documents.OpenAsync(path);
            DocumentViewModel? second = await harness.Documents.OpenAsync(path);

            Assert.Same(first, second);
            Assert.Single(harness.Registry.Documents);
        });

    [Fact]
    public void AFileThatCannotBeRead_IsReportedAndOpensNothing()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();

            DocumentViewModel? document = await harness.Documents.OpenAsync(harness.Folder.PathOf("missing.txt"));

            Assert.Null(document);
            (string title, string message) = Assert.Single(harness.Messages.Errors);
            Assert.Equal("This file could not be opened", title);
            Assert.DoesNotContain("locked", message, System.StringComparison.Ordinal);
            Assert.Empty(harness.Registry.Documents);
        });

    [Fact]
    public void AFileAnotherProgramLocks_IsReportedAsLocked_AndOpensNothing()
    {
        Assert.SkipUnless(System.OperatingSystem.IsWindows(), "Elsewhere, a lock between programs is advisory.");

        fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("locked.txt", "kept out");
            using FileStream holder = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            DocumentViewModel? text = await harness.Documents.OpenAsync(path);
            DocumentViewModel? hex = await harness.Documents.OpenHexAsync(path);

            Assert.Null(text);
            Assert.Null(hex);
            Assert.Empty(harness.Registry.Documents);
            Assert.Equal(2, harness.Messages.Errors.Count);
            Assert.All(harness.Messages.Errors, error =>
            {
                Assert.Equal("This file could not be opened", error.Title);
                Assert.Equal(
                    "locked.txt — Another program has it locked and lets no other program use it. Close it there, then try again.",
                    error.Message);
            });
        });
    }

    [Fact]
    public void ReopeningAFileAnotherProgramHasSinceLocked_IsReportedAsLocked()
    {
        Assert.SkipUnless(System.OperatingSystem.IsWindows(), "Elsewhere, a lock between programs is advisory.");

        fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("locked.txt", "kept out");
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;
            using FileStream holder = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            bool reopened = await harness.Documents.ReopenWithEncodingAsync(document, TextEncodings.Windows1252);

            Assert.False(reopened);
            Assert.Equal("kept out", document.Document.Text);
            (string title, string message) = Assert.Single(harness.Messages.Errors);
            Assert.Equal("This file could not be reopened", title);
            Assert.Contains("Close it there", message, System.StringComparison.Ordinal);
        });
    }

    [Fact]
    public void AFileAnotherProgramIsWriting_Opens()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("app.log", "started\n");

            // Held as a program writing a log holds it, for as long as the open runs.
            using FileStream writer = new(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);

            DocumentViewModel? document = await harness.Documents.OpenAsync(path);

            Assert.NotNull(document);
            Assert.Equal("started\n", document.Document.Text);
            Assert.Empty(harness.Messages.Errors);
        });

    [Fact]
    public void AFileAnotherProgramIsWriting_ComesBackWithTheSession_AndReopensInAnotherEncoding()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("app.log", new byte[] { 0x63, 0x61, 0x66, 0xC3, 0xA9 });
            using FileStream writer = new(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);

            DocumentViewModel? restored = await harness.Documents.RestoreAsync(new SessionDocument(path, "Untitled-1"));

            Assert.NotNull(restored);
            Assert.Equal("café", restored.Document.Text);

            Assert.True(await harness.Documents.ReopenWithEncodingAsync(restored, TextEncodings.Windows1252));
            Assert.Equal("cafÃ©", restored.Document.Text);
            Assert.Empty(harness.Messages.Errors);
        });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnAbandonedRead_LeavesTheBuffersAsTheyWere_AndReportsNothing(bool alreadyAbandoned)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("a.txt", new string('x', 4_000_000));
            string other = harness.Folder.Write("b.txt", new string('y', 4_000_000));
            DocumentViewModel document = (await harness.Documents.OpenAsync(other))!;
            using CancellationTokenSource abandoned = new();

            if (alreadyAbandoned)
            {
                await abandoned.CancelAsync();
            }

            List<Task> reads =
            [
                harness.Documents.OpenAsync(path, cancellationToken: abandoned.Token),
                harness.Documents.OpenAsync(path, forceText: true, abandoned.Token),
                harness.Documents.RestoreAsync(new SessionDocument(path, "Untitled-1"), abandoned.Token),
                harness.Documents.ReopenWithEncodingAsync(document, TextEncodings.Windows1252, abandoned.Token),
            ];

            if (alreadyAbandoned)
            {
                // Not once under way: the hex view reads nothing to open, and could be open before it is abandoned.
                reads.Add(harness.Documents.OpenHexAsync(path, abandoned.Token));
                reads.Add(harness.Documents.RestoreAsync(new SessionDocument(path, "Untitled-1", IsHex: true), abandoned.Token));
            }

            // Whatever has been read by now comes back to this thread, and finds the work abandoned.
            await abandoned.CancelAsync();

            foreach (Task read in reads)
            {
                await Assert.ThrowsAnyAsync<System.OperationCanceledException>(() => read);
            }

            Assert.Same(document, Assert.Single(harness.Registry.Documents));
            Assert.Equal(65001, document.Encoding.CodePage);
            Assert.Empty(harness.Messages.Errors);
        });

    [Fact]
    public void APathNoFileCanHave_IsReportedLikeAnyOtherFailure()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            DocumentViewModel document = harness.Documents.CreateUntitled();
            string path = harness.Folder.PathOf("a\0b.txt");

            Assert.Null(await harness.Documents.OpenAsync(path));
            Assert.Null(await harness.Documents.OpenHexAsync(path));
            Assert.False(await harness.Documents.SaveAsAsync(document, path));

            Assert.Equal(
                ["This file could not be opened", "This file could not be opened", "This file could not be saved"],
                harness.Messages.Errors.Select(error => error.Title));
            Assert.All(harness.Messages.Errors, error => Assert.EndsWith("This is not a valid path.", error.Message, System.StringComparison.Ordinal));
            Assert.True(document.IsUntitled);
        });

    [Fact]
    public void TextTypedWhileTheFileIsReadAgain_IsKept_AndTheUserTold()
        => fixture.RunAsync(async () =>
        {
            // Long enough for the read to still be under way when the call comes back.
            using EditorHarness harness = new();
            string path = harness.Folder.Write("a.txt", new string('x', 8_000_000));
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;

            Task<bool> reopening = harness.Documents.ReopenWithEncodingAsync(document, TextEncodings.Windows1252);
            Assert.False(reopening.IsCompleted);
            document.Document.Insert(0, "typed ");

            Assert.False(await reopening);
            Assert.Equal("typed xxx", document.Document.GetText(0, 9));
            Assert.True(document.Document.UndoStack.CanUndo);
            Assert.True(document.IsDirty);
            Assert.Equal("This file was not reopened", Assert.Single(harness.Messages.Errors).Title);

            // Once more, with nothing typed.
            Assert.True(await harness.Documents.ReopenWithEncodingAsync(document, TextEncodings.Windows1252));
            Assert.Equal("xxx", document.Document.GetText(0, 3));
            Assert.False(document.IsDirty);
        });

    [Fact]
    public void Saving_WritesTheTextInTheFilesOwnFormat()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("crlf.txt", "one\r\n");
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;
            document.Document.Insert(document.Document.TextLength, "two\n");

            bool saved = await harness.Documents.SaveAsync(document);

            Assert.True(saved);
            Assert.False(document.IsDirty);
            Assert.Equal("one\r\ntwo\r\n", File.ReadAllText(path));
        });

    [Fact]
    public void ABuffer_KnowsItsFilesStamp_AsItLastReadOrWroteIt()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("stamped.txt", "one\n");

            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;
            FileStamp? opened = document.DiskStamp;
            Assert.NotNull(opened);
            Assert.Equal(DocumentFile.Stamp(path), opened);

            document.Document.Insert(0, "zero\n");
            Assert.True(await harness.Documents.SaveAsync(document));
            Assert.Equal(DocumentFile.Stamp(path), document.DiskStamp);
            Assert.NotEqual(opened, document.DiskStamp);

            File.AppendAllText(path, "two\n");
            Assert.NotEqual(DocumentFile.Stamp(path), document.DiskStamp);
            Assert.True(await harness.Documents.ReopenWithEncodingAsync(document, TextEncodings.Windows1252));
            Assert.Equal(DocumentFile.Stamp(path), document.DiskStamp);
        });

    [Fact]
    public void ABufferWithNoFileRead_HasNoStamp()
        => fixture.Run(() =>
        {
            using EditorHarness harness = new();

            Assert.Null(harness.Documents.CreateUntitled().DiskStamp);
            Assert.Null(harness.Documents.CreateForMissingFile(harness.Folder.PathOf("later.txt")).DiskStamp);
        });

    [Fact]
    public void SavingOverAnotherProgramsChange_AsksFirst_AndOverwritesWhenToldTo()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("shared.txt", "one\n");
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;
            document.Document.Insert(0, "mine ");
            File.AppendAllText(path, "theirs\n");
            await harness.DiskChanges.CheckNowAsync();
            Assert.True(document.IsChangedOnDisk);
            harness.Confirm.Answers.Enqueue(true);

            Assert.True(await harness.Documents.SaveAsync(document));

            Assert.Equal(["This file has changed on disk"], harness.Confirm.Asked);
            Assert.Equal("mine one\n", File.ReadAllText(path));
            Assert.Equal(DocumentFile.Stamp(path), document.DiskStamp);
            Assert.False(document.IsChangedOnDisk);
            Assert.False(document.IsDirty);

            // Settled: the next save has nothing to ask about.
            document.Document.Insert(0, "again ");
            Assert.True(await harness.Documents.SaveAsync(document));
            Assert.Single(harness.Confirm.Asked);
        });

    [Fact]
    public void SavingOverAnotherProgramsChange_WritesNothingWhenDeclined()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("shared.txt", "one\n");
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;
            document.Document.Insert(0, "mine ");
            File.AppendAllText(path, "theirs\n");
            harness.Confirm.Answers.Enqueue(false);

            Assert.False(await harness.Documents.SaveAsync(document));

            Assert.Single(harness.Confirm.Asked);
            Assert.Equal("one\ntheirs\n", File.ReadAllText(path));
            Assert.Equal("mine one\n", document.Document.Text);
            Assert.True(document.IsDirty);
            Assert.Empty(harness.Messages.Errors);
        });

    [Fact]
    public void ABufferRefreshedUnderTheQuestion_IsSavedAsItIsShown()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("shared.txt", "one\n");
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;
            File.AppendAllText(path, "theirs\n");
            harness.Confirm.WhileAsked = harness.DiskChanges.CheckNowAsync;
            harness.Confirm.Answers.Enqueue(true);

            Assert.True(await harness.Documents.SaveAsync(document));

            Assert.Single(harness.Confirm.Asked);
            Assert.Equal("one\ntheirs\n", document.Document.Text);
            Assert.Equal(document.Document.Text, File.ReadAllText(path));
            Assert.False(document.IsDirty);
            Assert.Equal(DocumentFile.Stamp(path), document.DiskStamp);
        });

    [Fact]
    public void SavingAFileNobodyElseTouched_AsksNothing()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("mine.txt", "one\n");
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;

            document.Document.Insert(0, "a ");
            Assert.True(await harness.Documents.SaveAsync(document));
            document.Document.Insert(0, "b ");
            Assert.True(await harness.Documents.SaveAsync(document));

            Assert.Empty(harness.Confirm.Asked);
            Assert.Equal("b a one\n", File.ReadAllText(path));
        });

    [Fact]
    public void TwoSavesAtOnce_DoNotTakeEachOtherForAnotherProgram()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("mine.txt", "one\n");
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;

            for (int round = 0; round < 10; round++)
            {
                document.Document.Insert(0, "x");
                Task<bool> first = harness.Documents.SaveAsync(document);
                Task<bool> second = harness.Documents.SaveAsync(document);

                Assert.True(await first);
                Assert.True(await second);
            }

            Assert.Empty(harness.Confirm.Asked);
            Assert.False(document.IsBeingWritten);
            Assert.Equal(document.Document.Text, File.ReadAllText(path));
        });

    [Fact]
    public void SavingAFileThatIsGone_WritesItAgain_WithoutAsking()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("gone.txt", "one\n");
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;
            document.Document.Insert(0, "mine ");
            File.Delete(path);

            Assert.True(await harness.Documents.SaveAsync(document));

            Assert.Empty(harness.Confirm.Asked);
            Assert.Equal("mine one\n", File.ReadAllText(path));
        });

    [Theory]
    [InlineData(true, "kept\n")]
    [InlineData(false, "on disk\n")]
    public void SavingTextKeptByASessionWithoutAStamp_AsksFirst(bool answer, string expected)
        => fixture.RunAsync(async () =>
        {
            // As 1.25 wrote it: nothing says whether the file is still the one the text was typed over.
            using EditorHarness harness = new();
            string path = harness.Folder.Write("kept.txt", "on disk\n");
            DocumentViewModel document = (await harness.Documents.RestoreAsync(
                new SessionDocument(path, "Untitled-1", UnsavedText: "kept\n")))!;
            Assert.Null(document.DiskStamp);
            harness.Confirm.Answers.Enqueue(answer);

            Assert.Equal(answer, await harness.Documents.SaveAsync(document));

            Assert.Equal(["This file already exists"], harness.Confirm.Asked);
            Assert.Equal(expected, File.ReadAllText(path));
        });

    [Fact]
    public void SavingUnderAnotherName_LeavesTheQuestionToTheSavePicker()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("a.txt", "one\n");
            string other = harness.Folder.Write("b.txt", "other\n");
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;
            document.Document.Insert(0, "mine ");
            File.AppendAllText(path, "theirs\n");
            harness.Prompts.SavePaths.Enqueue(other);

            Assert.True(await harness.Documents.SaveAsAsync(document));

            Assert.Empty(harness.Confirm.Asked);
            Assert.Equal("mine one\n", File.ReadAllText(other));
            Assert.Equal("one\ntheirs\n", File.ReadAllText(path));
        });

    [Theory]
    [InlineData(true, "mine one\n", "b.txt")]
    [InlineData(false, "other\n", "a.txt")]
    public void SavingOverAFileNamedByACommand_AsksFirst(bool answer, string kept, string title)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string other = harness.Folder.Write("b.txt", "other\n");
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "one\n"));
            DocumentViewModel document = harness.Workspace.ActiveDocument!;
            document.Document.Insert(0, "mine ");
            harness.Confirm.Answers.Enqueue(answer);

            await harness.ExCommands.ExecuteAsync(harness.Workspace, harness.Workspace.ActivePane, new VimExRequest(VimExCommand.Write, "b.txt"));

            Assert.Equal(["This file already exists"], harness.Confirm.Asked);
            Assert.Equal(kept, File.ReadAllText(other));
            Assert.Equal(title, document.Title);
            Assert.Equal(!answer, document.IsDirty);
        });

    [Theory]
    [InlineData("a.txt")]
    [InlineData("new.txt")]
    public void SavingToItsOwnFile_OrToANewOne_AsksNothing(string name)
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.txt", "one\n"));
            harness.Workspace.ActiveDocument!.Document.Insert(0, "mine ");

            await harness.ExCommands.ExecuteAsync(harness.Workspace, harness.Workspace.ActivePane, new VimExRequest(VimExCommand.Write, name));

            Assert.Empty(harness.Confirm.Asked);
            Assert.Equal("mine one\n", File.ReadAllText(harness.Folder.PathOf(name)));
        });

    [Fact]
    public void AFileThatAppearedUnderANewName_IsAskedAboutBeforeItIsReplaced()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.PathOf("new.txt");
            DocumentViewModel document = harness.Documents.CreateForMissingFile(path);
            document.Document.Text = "mine";
            File.WriteAllText(path, "theirs");

            Assert.False(await harness.Documents.SaveAsync(document));

            Assert.Equal(["This file already exists"], harness.Confirm.Asked);
            Assert.Equal("theirs", File.ReadAllText(path));
        });

    [Fact]
    public void SavingAnUntitledBuffer_AsksWhereAndAdoptsThatFile()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            DocumentViewModel document = harness.Documents.CreateUntitled();
            document.Document.Text = "new text";
            string target = harness.Folder.PathOf("named.txt");
            harness.Prompts.SavePaths.Enqueue(target);

            bool saved = await harness.Documents.SaveAsync(document);

            Assert.True(saved);
            Assert.Equal("Untitled-1", harness.Prompts.LastSuggestedName);
            Assert.Equal(target, document.FilePath);
            Assert.Equal("new text", File.ReadAllText(target));
            Assert.Same(document, harness.Registry.Find(target));
        });

    [Fact]
    public void CancellingTheSavePicker_WritesNothing()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            DocumentViewModel document = harness.Documents.CreateUntitled();
            document.Document.Text = "unsaved";

            bool saved = await harness.Documents.SaveAsync(document);

            Assert.False(saved);
            Assert.True(document.IsUntitled);
            Assert.True(document.IsDirty);
        });

    [Fact]
    public void SavingOverAFileOpenInAnotherBuffer_IsRefused()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string other = harness.Folder.Write("other.txt", "keep me");
            await harness.Documents.OpenAsync(other);
            DocumentViewModel document = harness.Documents.CreateUntitled();

            bool saved = await harness.Documents.SaveAsAsync(document, other);

            Assert.False(saved);
            Assert.Equal("keep me", File.ReadAllText(other));
            Assert.Single(harness.Messages.Errors);
        });

    [Fact]
    public void TextTheEncodingCannotHold_IsReportedAndTheBufferStaysDirty()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("latin.txt", new byte[] { 0xE9, 0x0A });
            DocumentViewModel document = (await harness.Documents.OpenAsync(path))!;
            document.Document.Insert(0, "日本");

            bool saved = await harness.Documents.SaveAsync(document);

            Assert.False(saved);
            Assert.True(document.IsDirty);
            Assert.Equal(new byte[] { 0xE9, 0x0A }, File.ReadAllBytes(path));
            Assert.Contains("Windows-1252", Assert.Single(harness.Messages.Errors).Message, System.StringComparison.Ordinal);
        });

    [Fact]
    public void ANewBuffer_UsesTheDefaultLineEndingAndIndentationFromTheSettings()
        => fixture.Run(() =>
        {
            using EditorHarness harness = new(settings =>
            {
                settings.DefaultLineEnding = LineEndingStyle.CrLf;
                settings.IndentWithTabs = true;
                settings.IndentSize = 8;
            });

            DocumentViewModel document = harness.Documents.CreateUntitled();

            Assert.Equal(LineEndingStyle.CrLf, document.Format.LineEndings);
            Assert.Equal(Indentation.Tabs(8), document.Indentation);
            Assert.Equal(Encoding.UTF8.CodePage, document.Format.Encoding.CodePage);
            Assert.False(document.Format.HasByteOrderMark);
        });
}
