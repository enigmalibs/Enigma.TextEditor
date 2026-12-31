using System;
using Enigma.TextEditor.Core.Files;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Files;

/// <summary>
/// The one rule that says whether two paths are the same file.
/// </summary>
public sealed class FilePathsTests
{
    [Fact]
    public void TwoPathsThatDifferInCase_AreOneFile_WhereTheFileSystemsIgnoreCase()
    {
        bool ignored = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();

        Assert.Equal(ignored, FilePaths.Comparer.Equals("/project/a.txt", "/project/A.txt"));
        Assert.Equal(ignored, string.Equals("/project/a.txt", "/project/A.txt", FilePaths.Comparison));
        Assert.True(FilePaths.Comparer.Equals("/project/a.txt", "/project/a.txt"));
    }
}
