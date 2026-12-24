using System;
using System.Collections.Generic;
using System.IO;
using AvaloniaEdit.Document;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Desktop.ViewModels;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.ViewModels;

public sealed class DocumentViewModelTests
{
    private static readonly FileStamp Stamp = new(42, new DateTime(2026, 12, 24, 8, 0, 0, DateTimeKind.Utc));

    [Fact]
    public void AFreshBuffer_IsNotDirty()
        => Assert.False(Create("text").IsDirty);

    [Fact]
    public void AnEdit_MakesItDirtyAndUndoingTheEdit_MakesItCleanAgain()
    {
        DocumentViewModel document = Create("text");

        document.Document.Insert(0, "more ");
        Assert.True(document.IsDirty);

        document.Document.UndoStack.Undo();
        Assert.False(document.IsDirty);
    }

    [Fact]
    public void Saving_TheVersionOnScreen_MakesItClean()
    {
        DocumentViewModel document = Create("text");
        document.Document.Insert(0, "x");

        document.MarkSaved(Path.Combine(Path.GetTempPath(), "saved.txt"), document.Document.Version);

        Assert.False(document.IsDirty);
        Assert.Equal("saved.txt", document.Title);
    }

    [Fact]
    public void AnEditMadeWhileTheSaveWasInFlight_KeepsItDirty()
    {
        DocumentViewModel document = Create("text");
        document.Document.Insert(0, "x");
        ITextSourceVersion written = document.Document.Version;
        document.Document.Insert(0, "y");

        document.MarkSaved(Path.Combine(Path.GetTempPath(), "saved.txt"), written);

        Assert.True(document.IsDirty);
    }

    [Fact]
    public void AnUntitledBuffer_GoesByItsUntitledNameUntilSaved()
    {
        DocumentViewModel document = new(null, "Untitled-3", new DocumentContent(string.Empty, TextFileFormat.Default), Indentation.Default);

        Assert.True(document.IsUntitled);
        Assert.Equal("Untitled-3", document.Title);
        Assert.Equal("Untitled-3", document.ToolTip);

        string path = Path.Combine(Path.GetTempPath(), "named.txt");
        document.MarkSaved(path, document.Document.Version);

        Assert.False(document.IsUntitled);
        Assert.Equal("named.txt", document.Title);
        Assert.Equal(path, document.ToolTip);
    }

    [Fact]
    public void AReload_ReplacesTheTextWithoutMakingItDirtyOrUndoable()
    {
        DocumentViewModel document = Create("old");
        document.Document.Insert(0, "edited ");

        document.ApplyReload(new DocumentContent("new", TextFileFormat.Default.With(LineEndingStyle.CrLf)));

        Assert.Equal("new", document.Document.Text);
        Assert.False(document.IsDirty);
        Assert.False(document.Document.UndoStack.CanUndo);
        Assert.Equal(LineEndingStyle.CrLf, document.Format.LineEndings);
    }

    [Fact]
    public void AnAppendOnDisk_IsTakenInPlace_AndTheBufferIsItsFileAgain()
    {
        DocumentViewModel document = Create("one\n");
        List<(string Event, TextSplice Change, string Text)> raised = [];
        document.Refreshing += (_, e) => raised.Add(("refreshing", e.Change, document.Document.Text));
        document.Refreshed += (_, e) => raised.Add(("refreshed", e.Change, document.Document.Text));

        TextSplice change = ApplyDiskText(document, "one\ntwo\n");

        Assert.Equal("one\ntwo\n", document.Document.Text);
        Assert.False(document.IsDirty);
        Assert.Equal(Stamp, document.DiskStamp);
        Assert.Equal([("refreshing", change, "one\n"), ("refreshed", change, "one\ntwo\n")], raised);
    }

    [Fact]
    public void ADiskChange_TakesTheUndoHistoryWithIt()
    {
        DocumentViewModel document = CreateSavedWithHistory();

        ApplyDiskText(document, document.Document.Text + "more\n");

        Assert.False(document.Document.UndoStack.CanUndo);
        Assert.False(document.IsDirty);

        // And the next edit is an edit like any other.
        document.Document.Insert(0, "x");
        Assert.True(document.IsDirty);
        document.Document.UndoStack.Undo();
        Assert.False(document.IsDirty);
    }

    [Fact]
    public void AFileWrittenAgainAsItWas_ChangesNothingButTheStamp()
    {
        DocumentViewModel document = CreateSavedWithHistory();
        List<string> raised = RecordRefreshes(document);

        ApplyDiskText(document, document.Document.Text);

        Assert.Empty(raised);
        Assert.Equal(Stamp, document.DiskStamp);
        Assert.True(document.Document.UndoStack.CanUndo);
        Assert.False(document.IsDirty);
    }

    [Fact]
    public void AFileWrittenAgainWithOtherLineEndings_IsWrittenBackWithThem()
    {
        DocumentViewModel document = Create("one\n");
        List<string> raised = RecordRefreshes(document);
        TextFileFormat format = TextFileFormat.Default.With(LineEndingStyle.CrLf);

        document.ApplyDiskChange(new DocumentContent("one\n", format), TextSplice.Between("one\n", "one\n"));

        Assert.Equal(LineEndingStyle.CrLf, document.Format.LineEndings);
        Assert.Equal(LineEndingStyle.CrLf, document.FileFormat.LineEndings);
        Assert.Empty(raised);
        Assert.False(document.IsDirty);
    }

    [Fact]
    public void ABufferWithUnsavedChanges_DoesNotTakeADiskChange()
    {
        DocumentViewModel document = Create("one\n");
        document.Document.Insert(0, "mine ");
        List<string> raised = RecordRefreshes(document);

        Assert.Throws<InvalidOperationException>(() => ApplyDiskText(document, "theirs\n"));

        Assert.Equal("mine one\n", document.Document.Text);
        Assert.True(document.IsDirty);
        Assert.Null(document.DiskStamp);
        Assert.Empty(raised);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(2, 3)]
    [InlineData(5, 0)]
    [InlineData(2, -1)]
    public void ADiskChangeOutsideTheText_IsRefused(int offset, int removalLength)
    {
        DocumentViewModel document = Create("one\n");

        Assert.Throws<ArgumentOutOfRangeException>(
            () => document.ApplyDiskChange(new DocumentContent("x", TextFileFormat.Default), new TextSplice(offset, removalLength, "x")));

        Assert.Equal("one\n", document.Document.Text);
    }

    [Fact]
    public void AnAnchorInTheText_StaysOnItsCharacterThroughADiskChange()
    {
        DocumentViewModel document = Create("one\ntwo\n");
        TextAnchor anchor = document.Document.CreateAnchor(5);

        ApplyDiskText(document, "one\ntwo\nthree\n");
        Assert.False(anchor.IsDeleted);
        Assert.Equal(5, anchor.Offset);

        ApplyDiskText(document, "zero\none\ntwo\nthree\n");
        Assert.False(anchor.IsDeleted);
        Assert.Equal(10, anchor.Offset);
    }

    [Fact]
    public void ReadingOrWritingTheFile_ClearsTheChangedOnDiskMark()
    {
        DocumentViewModel document = Create("one\n");

        document.IsChangedOnDisk = true;
        ApplyDiskText(document, "two\n");
        Assert.False(document.IsChangedOnDisk);

        document.IsChangedOnDisk = true;
        document.ApplyReload(new DocumentContent("three\n", TextFileFormat.Default) { Stamp = Stamp });
        Assert.False(document.IsChangedOnDisk);
        Assert.Equal(Stamp, document.DiskStamp);

        document.IsChangedOnDisk = true;
        document.MarkSaved(document.FilePath!, document.Document.Version, diskStamp: null);
        Assert.False(document.IsChangedOnDisk);
        Assert.Null(document.DiskStamp);
    }

    // What the application does with a file read again: the run that differs, and the stamp it was read with.
    private static TextSplice ApplyDiskText(DocumentViewModel document, string text)
    {
        TextSplice change = TextSplice.Between(document.Document.Text, text);
        document.ApplyDiskChange(new DocumentContent(text, TextFileFormat.Default) { Stamp = Stamp }, change);

        return change;
    }

    private static List<string> RecordRefreshes(DocumentViewModel document)
    {
        List<string> raised = [];
        document.Refreshing += (_, _) => raised.Add(nameof(DocumentViewModel.Refreshing));
        document.Refreshed += (_, _) => raised.Add(nameof(DocumentViewModel.Refreshed));

        return raised;
    }

    private static DocumentViewModel CreateSavedWithHistory()
    {
        DocumentViewModel document = Create("one\n");
        document.Document.Insert(0, "edited ");
        document.MarkSaved(document.FilePath!, document.Document.Version);
        Assert.True(document.Document.UndoStack.CanUndo);
        Assert.False(document.IsDirty);

        return document;
    }

    private static DocumentViewModel Create(string text)
        => new(
            Path.Combine(Path.GetTempPath(), "file.txt"),
            "Untitled-1",
            new DocumentContent(text, TextFileFormat.Default),
            Indentation.Default);
}
