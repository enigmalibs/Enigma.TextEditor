using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Enigma.TextEditor.Core.Documents;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Documents;

/// <summary>
/// A file another program has open is still read: the other program is played by a second handle on the file, held
/// open while the read runs, with the access and sharing that program would ask for.
/// </summary>
public sealed class DocumentFileSharingTests
{
    private const string Text = "line one\nline two\n";

    public static TheoryData<FileAccess, FileShare> HoldersThatLetOthersRead => new()
    {
        // A program writing a log, sharing it with readers and writers.
        { FileAccess.Write, FileShare.ReadWrite },

        // A spreadsheet or a word processor: it reads and writes, and lets others only read.
        { FileAccess.ReadWrite, FileShare.Read },

        // A program that lets anything happen to the file, even its deletion.
        { FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete },

        // A program that only reads it, and lets others only read.
        { FileAccess.Read, FileShare.Read },
    };

    [Theory]
    [MemberData(nameof(HoldersThatLetOthersRead))]
    public async Task AFileAnotherProgramHasOpen_IsRead(FileAccess access, FileShare share)
    {
        using TempDocumentFolder folder = new();
        string path = folder.WriteBytes("held.txt", Encoding.UTF8.GetBytes(Text));

        using (new FileStream(path, FileMode.Open, access, share))
        {
            DocumentContent content = await DocumentFile.ReadAsync(path, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(Text, content.Text);
        }
    }

    [Theory]
    [MemberData(nameof(HoldersThatLetOthersRead))]
    public async Task AFileAnotherProgramHasOpen_IsProbed(FileAccess access, FileShare share)
    {
        using TempDocumentFolder folder = new();
        string path = folder.WriteBytes("held.txt", Encoding.UTF8.GetBytes(Text));

        using (new FileStream(path, FileMode.Open, access, share))
        {
            FileProbe probe = await DocumentFile.ProbeAsync(path, TestContext.Current.CancellationToken);

            Assert.Equal(Encoding.UTF8.GetByteCount(Text), probe.Length);
            Assert.False(probe.LooksBinary);
        }
    }

    [Fact]
    public async Task WhatAnotherProgramWroteBeforeTheRead_IsInTheText()
    {
        using TempDocumentFolder folder = new();
        string path = folder.WriteBytes("growing.log", Encoding.UTF8.GetBytes("first\n"));

        using FileStream writer = new(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        writer.Write(Encoding.UTF8.GetBytes("second\n"));
        writer.Flush();

        DocumentContent content = await DocumentFile.ReadAsync(path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("first\nsecond\n", content.Text);
    }

    [Fact]
    public async Task AFileAnotherProgramSharesWithNoOne_CannotBeRead()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Elsewhere, a lock between programs is advisory.");

        using TempDocumentFolder folder = new();
        string path = folder.WriteBytes("locked.txt", Encoding.UTF8.GetBytes(Text));

        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            await Assert.ThrowsAnyAsync<IOException>(
                () => DocumentFile.ReadAsync(path, cancellationToken: TestContext.Current.CancellationToken));
        }
    }

    [Fact]
    public async Task AFileBeyondTheLimit_IsStillRefused_WhileAnotherProgramHasItOpen()
    {
        using TempDocumentFolder folder = new();
        string path = folder.Combine("huge.log");

        using FileStream writer = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite);
        writer.SetLength(DocumentFile.MaximumBytes + 1);
        writer.Flush();

        await Assert.ThrowsAsync<FileTooLargeException>(
            () => DocumentFile.ReadAsync(path, cancellationToken: TestContext.Current.CancellationToken));
    }
}
