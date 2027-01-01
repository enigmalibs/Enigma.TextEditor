namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// A block of the Markdown preview that should be brought to the top of the view.
/// </summary>
/// <param name="Index">Its index among the blocks.</param>
/// <param name="IsExact">
/// Whether it goes to the top whatever is above it; otherwise the view stays at the start of the text when the block is on
/// the first screen anyway.
/// </param>
public sealed record MarkdownBlockRequest(int Index, bool IsExact);
