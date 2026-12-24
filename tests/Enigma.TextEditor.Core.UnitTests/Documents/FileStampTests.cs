using System;
using System.IO;
using System.Text;
using Enigma.TextEditor.Core.Documents;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Documents;

/// <summary>
/// Tests for the stamp that says whether a file was written since it was last looked at, over real files.
/// </summary>
public sealed class FileStampTests
{
    [Fact]
    public void AMissingFile_HasNone()
    {
        using TempDocumentFolder folder = new();

        Assert.Null(DocumentFile.Stamp(folder.Combine("missing.log")));
    }

    [Fact]
    public void AFolder_HasNone()
    {
        using TempDocumentFolder folder = new();

        Assert.Null(DocumentFile.Stamp(folder.Root));
    }

    [Fact]
    public void AFile_HasItsLengthInBytes()
    {
        using TempDocumentFolder folder = new();
        string path = folder.WriteBytes("a.log", Encoding.UTF8.GetBytes("é\n"));

        FileStamp? stamp = DocumentFile.Stamp(path);

        Assert.Equal(3, stamp?.Length);
        Assert.Equal(File.GetLastWriteTimeUtc(path), stamp?.LastWriteTimeUtc);
    }

    [Fact]
    public void AFileAppendedTo_HasAnotherStamp()
    {
        using TempDocumentFolder folder = new();
        string path = folder.WriteBytes("a.log", Encoding.UTF8.GetBytes("one\n"));
        FileStamp? before = DocumentFile.Stamp(path);

        File.AppendAllText(path, "two\n");

        Assert.NotEqual(before, DocumentFile.Stamp(path));
    }

    [Fact]
    public void AFileRewrittenAtTheSameLength_HasAnotherStamp()
    {
        using TempDocumentFolder folder = new();
        string path = folder.WriteBytes("a.log", Encoding.UTF8.GetBytes("one\n"));
        FileStamp? before = DocumentFile.Stamp(path);

        File.WriteAllText(path, "two\n");
        File.SetLastWriteTimeUtc(path, File.GetLastWriteTimeUtc(path).AddSeconds(2));

        FileStamp? after = DocumentFile.Stamp(path);
        Assert.Equal(before?.Length, after?.Length);
        Assert.NotEqual(before, after);
    }

    [Fact]
    public void AFileNobodyWrites_KeepsItsStamp()
    {
        using TempDocumentFolder folder = new();
        string path = folder.WriteBytes("a.log", Encoding.UTF8.GetBytes("one\n"));

        Assert.Equal(DocumentFile.Stamp(path), DocumentFile.Stamp(path));
    }

    [Fact]
    public void ASymbolicLink_GivesItsTargetsStamp()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Creating a symbolic link needs a privilege there.");

        using TempDocumentFolder folder = new();
        string target = folder.WriteBytes("target.log", Encoding.UTF8.GetBytes("a text longer than any path to it\n"));
        string link = folder.Combine("link.log");
        File.CreateSymbolicLink(link, target);

        Assert.Equal(34, DocumentFile.Stamp(link)?.Length);
        Assert.Equal(DocumentFile.Stamp(target), DocumentFile.Stamp(link));
    }

    [Fact]
    public void AnEmptyPath_IsRefused() => Assert.ThrowsAny<ArgumentException>(() => DocumentFile.Stamp("  "));
}
