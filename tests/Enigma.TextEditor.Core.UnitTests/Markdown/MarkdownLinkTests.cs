using System.IO;
using Enigma.TextEditor.Core.Markdown;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Markdown;

/// <summary>
/// Where a link may lead: the web, a mail, a heading and a file, and nothing else.
/// </summary>
public sealed class MarkdownLinkTests
{
    [Theory]
    [InlineData("https://example.org/a?b=c#d", MarkdownLinkKind.Web, "https://example.org/a?b=c#d")]
    [InlineData("HTTP://example.org", MarkdownLinkKind.Web, "http://example.org/")]
    [InlineData(" https://example.org/a b ", MarkdownLinkKind.Web, "https://example.org/a%20b")]
    [InlineData("mailto:someone@example.org", MarkdownLinkKind.Web, "mailto:someone@example.org")]
    [InlineData("#what-is-new", MarkdownLinkKind.Heading, "what-is-new")]
    [InlineData("#caf%C3%A9", MarkdownLinkKind.Heading, "café")]
    [InlineData("#", MarkdownLinkKind.Heading, "")]
    [InlineData("docs/plan.md", MarkdownLinkKind.File, "docs/plan.md")]
    [InlineData("../my%20notes.md#part", MarkdownLinkKind.File, "../my notes.md")]
    [InlineData("image.png?raw=true", MarkdownLinkKind.File, "image.png")]
    [InlineData("/etc/hosts", MarkdownLinkKind.File, "/etc/hosts")]
    [InlineData(@"C:\notes\a.md", MarkdownLinkKind.File, @"C:\notes\a.md")]
    public void Of_KnowsWhereALinkLeads(string url, MarkdownLinkKind kind, string target)
        => Assert.Equal(new MarkdownLink(kind, target), MarkdownLink.Of(url));

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///etc/passwd")]
    [InlineData("vscode://file/a")]
    [InlineData("ms-msdt:/id")]
    [InlineData("data:text/html,x")]
    [InlineData("http://")]
    [InlineData("//example.org/share/a.md")]
    [InlineData(@"\\server\share\a.md")]
    [InlineData(@"/\server\share")]
    [InlineData("%2F%2Fserver/share")]
    [InlineData("%5C%5Cserver%5Cshare")]
    [InlineData(@"\%3F%3F\UNC\server\share")]
    [InlineData("a%00b")]
    [InlineData("a%0Ab")]
    [InlineData("?raw")]
    [InlineData("")]
    [InlineData(null)]
    public void Of_RefusesEverythingElse(string? url)
    {
        MarkdownLink link = MarkdownLink.Of(url);

        Assert.Equal(MarkdownLinkKind.Refused, link.Kind);
        Assert.Null(link.PathFrom(Path.GetTempPath()));
    }

    [Fact]
    public void PathFrom_StartsFromTheFolder()
    {
        string folder = Path.Combine(Path.GetTempPath(), "docs", "plan");

        Assert.Equal(Path.Combine(Path.GetTempPath(), "docs", "a.md"), MarkdownLink.Of("../a.md").PathFrom(folder));
        Assert.Null(MarkdownLink.Of("../a.md").PathFrom(null));
        Assert.Null(MarkdownLink.Of("https://example.org").PathFrom(folder));

        string full = Path.Combine(Path.GetTempPath(), "b.md");
        Assert.Equal(full, MarkdownLink.Of(full.Replace('\\', '/')).PathFrom(null)?.Replace('/', Path.DirectorySeparatorChar));
    }
}
