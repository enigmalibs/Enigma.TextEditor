using Enigma.TextEditor.Core.Markdown;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Markdown;

/// <summary>
/// A task's marker, read and written.
/// </summary>
public sealed class MarkdownTaskTests
{
    [Theory]
    [InlineData("[ ]", false)]
    [InlineData("[x]", true)]
    [InlineData("[X]", true)]
    public void AMarker_SaysWhetherTheTaskIsDone(string marker, bool isDone)
        => Assert.Equal(isDone, MarkdownTask.IsDone(marker));

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("[y]")]
    [InlineData("[  ]")]
    [InlineData("x] ")]
    [InlineData("(x)")]
    public void AnythingElse_IsNoMarker(string text) => Assert.Null(MarkdownTask.IsDone(text));

    [Theory]
    [InlineData(true, "[x]")]
    [InlineData(false, "[ ]")]
    public void TheMark_ReplacesOneCharacterOfTheMarker(bool isDone, string expected)
    {
        char[] marker = [.. "[?]"];
        marker[MarkdownTask.MarkIndex] = MarkdownTask.MarkOf(isDone);

        Assert.Equal(expected, new string(marker));
        Assert.Equal(MarkdownTask.Length, marker.Length);
    }
}
