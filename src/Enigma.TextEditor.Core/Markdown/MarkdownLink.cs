using System;
using System.IO;
using System.Linq;

namespace Enigma.TextEditor.Core.Markdown;

/// <summary>
/// Where a link or an image of a Markdown text leads.
/// </summary>
/// <param name="Kind">The kind of place.</param>
/// <param name="Target">
/// The place: an absolute address for <see cref="MarkdownLinkKind.Web"/>, a heading's anchor without its <c>#</c>, a path
/// for <see cref="MarkdownLinkKind.File"/>, and what was written for <see cref="MarkdownLinkKind.Refused"/>.
/// </param>
/// <remarks>
/// A text is opened from anywhere, so what its links may reach is a short list rather than all but a few: any other
/// scheme can start a program. A path that names another machine is refused too: on Windows, looking at it is enough to
/// send that machine the user's credentials.
/// </remarks>
public sealed record MarkdownLink(MarkdownLinkKind Kind, string Target)
{
    /// <summary>
    /// Reads a link as it is written.
    /// </summary>
    /// <param name="url">What stands between the parentheses.</param>
    /// <returns>Where it leads.</returns>
    public static MarkdownLink Of(string? url)
    {
        string written = url?.Trim() ?? string.Empty;

        if (written.StartsWith('#'))
        {
            return new MarkdownLink(MarkdownLinkKind.Heading, Uri.UnescapeDataString(written[1..]));
        }

        if (HasScheme(written))
        {
            return Uri.TryCreate(written, UriKind.Absolute, out Uri? address)
                && ((address.Scheme == Uri.UriSchemeHttp) || (address.Scheme == Uri.UriSchemeHttps) || (address.Scheme == Uri.UriSchemeMailto))
                    ? new MarkdownLink(MarkdownLinkKind.Web, address.AbsoluteUri)
                    : new MarkdownLink(MarkdownLinkKind.Refused, written);
        }

        // What follows is for a web server, or a place in the file.
        int end = written.IndexOfAny(['#', '?']);
        string path = Uri.UnescapeDataString(end < 0 ? written : written[..end]);

        return (path.Length == 0) || path.Any(char.IsControl) || IsElsewhere(path)
            ? new MarkdownLink(MarkdownLinkKind.Refused, written)
            : new MarkdownLink(MarkdownLinkKind.File, path);
    }

    /// <summary>
    /// The file the link leads to.
    /// </summary>
    /// <param name="folder">The folder of the text the link is in, or <see langword="null"/> when it is in none yet.</param>
    /// <returns>
    /// Its full path, or <see langword="null"/> when the link is not to a file, or when its path starts from a folder
    /// there is none of.
    /// </returns>
    public string? PathFrom(string? folder)
    {
        if ((Kind != MarkdownLinkKind.File) || ((folder is null) && !Path.IsPathFullyQualified(Target)))
        {
            return null;
        }

        return Path.GetFullPath(folder is null ? Target : Path.Combine(folder, Target));
    }

    // A letter and a colon are a drive.
    private static bool HasScheme(string written)
    {
        int colon = written.IndexOf(':', StringComparison.Ordinal);

        return (colon > 1)
            && char.IsAsciiLetter(written[0])
            && written.AsSpan(0, colon).IndexOfAnyExcept("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-.") < 0;
    }

    // \\server\share, //server/share, and \??\, which Windows reads as the start of any path at all.
    private static bool IsElsewhere(string path)
        => (path.Length > 1) && (path[0] is '/' or '\\') && (path[1] is '/' or '\\' or '?');
}
