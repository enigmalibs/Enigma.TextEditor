using AvaloniaEdit.Document;
using Enigma.TextEditor.Core.Markdown;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// A document's text parsed as Markdown.
/// </summary>
/// <param name="Text">The Markdown.</param>
/// <param name="Version">The version of the document it was parsed from.</param>
public sealed record ParsedMarkdown(MarkdownText Text, ITextSourceVersion Version);
