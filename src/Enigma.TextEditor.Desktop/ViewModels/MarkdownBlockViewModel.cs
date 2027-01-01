using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.TextEditor.Core.Markdown;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// One block of the Markdown preview, wherever the text around it moves it.
/// </summary>
/// <remarks>
/// It stays the same object while the block is edited, so that the list keeps its place and its control, which then shows
/// the new <see cref="Block"/>.
/// </remarks>
public sealed class MarkdownBlockViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownBlockViewModel"/> class.
    /// </summary>
    /// <param name="block">The block.</param>
    public MarkdownBlockViewModel(MarkdownBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);

        Block = block;
        Start = block.Start;
    }

    /// <summary>
    /// Gets or sets what the block shows.
    /// </summary>
    public MarkdownBlock Block { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets where the block starts in the text as last parsed — which <see cref="Block"/>, parsed when the block
    /// was last changed, no longer says.
    /// </summary>
    public int Start { get; set; }
}
