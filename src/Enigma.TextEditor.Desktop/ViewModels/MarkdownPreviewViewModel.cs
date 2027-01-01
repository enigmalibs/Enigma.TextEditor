using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AvaloniaEdit.Document;
using Enigma.TextEditor.Core.Markdown;
using Enigma.TextEditor.Desktop.Services;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// The active document, shown as the Markdown it holds.
/// </summary>
/// <remarks>
/// Offered for Markdown and for plain text: an untitled document, and a file whose name says nothing, have no language
/// until they are given one.
/// </remarks>
public sealed class MarkdownPreviewViewModel : DocumentPanelViewModel<MarkdownText>
{
    private const string MarkdownLanguageId = "markdown";

    private MarkdownText _text = MarkdownText.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownPreviewViewModel"/> class.
    /// </summary>
    /// <param name="preferences">The editor's font and size, which the preview is set in.</param>
    /// <param name="time">The clock a change is waited for on.</param>
    public MarkdownPreviewViewModel(EditorPreferences preferences, TimeProvider time)
        : base(time)
        => Preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));

    /// <summary>
    /// Gets the editor's font, which code is set in, and its size, which everything is measured from.
    /// </summary>
    public EditorPreferences Preferences { get; }

    /// <summary>
    /// Gets the blocks of the text, in order.
    /// </summary>
    public ObservableCollection<MarkdownBlockViewModel> Blocks { get; } = [];

    /// <summary>
    /// Whether a document can be shown as Markdown.
    /// </summary>
    /// <param name="document">The document, or <see langword="null"/> for none.</param>
    /// <returns>Whether it can.</returns>
    public static bool CanShow(DocumentViewModel? document)
        => document is { IsHex: false } && (document.Language.IsPlainText || IsMarkdown(document.Language));

    /// <inheritdoc />
    protected override string? RefusalOf(DocumentViewModel? document)
        => document switch
        {
            null => "No document is open.",
            _ when CanShow(document) => null,
            { IsHex: true } => "This tab shows a file's bytes, which have no Markdown preview.",
            _ => $"The preview is for Markdown and plain text. This document is {document.Language.DisplayName}.",
        };

    /// <inheritdoc />
    protected override bool DependsOn(string? propertyName) => propertyName is nameof(DocumentViewModel.Language);

    /// <inheritdoc />
    protected override Func<MarkdownText> Prepare(DocumentViewModel document)
    {
        ArgumentNullException.ThrowIfNull(document);

        ITextSource snapshot = document.Document.CreateSnapshot();

        return () => snapshot.TextLength > MarkdownText.MaximumLength ? MarkdownText.TooLong : MarkdownText.Parse(snapshot.Text);
    }

    /// <inheritdoc />
    protected override void Apply(MarkdownText result)
    {
        ArgumentNullException.ThrowIfNull(result);

        (int leading, int trailing) = result.UnchangedSince(_text);
        IReadOnlyList<MarkdownBlock> blocks = result.Blocks;
        int changed = blocks.Count - leading - trailing;
        int stale = Blocks.Count - leading - trailing;

        // One for one first: a block replaced in place leaves the list's scroll alone, and typing in a block is just that.
        for (int index = 0; index < changed; index++)
        {
            MarkdownBlockViewModel block = new(blocks[leading + index]);

            if (index < stale)
            {
                Blocks[leading + index] = block;
            }
            else
            {
                Blocks.Insert(leading + index, block);
            }
        }

        for (int index = stale; index > changed; index--)
        {
            Blocks.RemoveAt(leading + index - 1);
        }

        for (int index = 0; index < blocks.Count; index++)
        {
            Blocks[index].Start = blocks[index].Start;
        }

        _text = result;
        Message = result.Problem ?? (blocks.Count == 0 ? "There is nothing to preview yet." : null);
    }

    /// <inheritdoc />
    protected override void Clear()
    {
        _text = MarkdownText.Empty;
        Blocks.Clear();
    }

    private static bool IsMarkdown(LanguageInfo language)
        => string.Equals(language.Id, MarkdownLanguageId, StringComparison.Ordinal);
}
