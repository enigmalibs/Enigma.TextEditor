using System;
using Enigma.TextEditor.Core.Markdown;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// One block of the Markdown preview. It stays the same object for as long as the block looks the same, wherever the text
/// around it moves it.
/// </summary>
public sealed class MarkdownBlockViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownBlockViewModel"/> class.
    /// </summary>
    /// <param name="block">The block.</param>
    public MarkdownBlockViewModel(MarkdownBlock block)
    {
        Block = block ?? throw new ArgumentNullException(nameof(block));
        Start = block.Start;
    }

    /// <summary>
    /// Gets what the block shows.
    /// </summary>
    public MarkdownBlock Block { get; }

    /// <summary>
    /// Gets or sets where the block starts in the text as last parsed — which <see cref="Block"/>, parsed when the block
    /// was last changed, no longer says.
    /// </summary>
    public int Start { get; set; }
}
