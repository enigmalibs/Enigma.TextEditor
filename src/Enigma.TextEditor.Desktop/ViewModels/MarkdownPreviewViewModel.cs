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
public sealed class MarkdownPreviewViewModel : DocumentPanelViewModel<ParsedMarkdown>
{
    private const string MarkdownLanguageId = "markdown";

    private MarkdownText _text = MarkdownText.Empty;

    // The version of the document the blocks are of, which a place in them is carried on from.
    private ITextSourceVersion? _version;

    // Where in the text the view is to start once there is something in it.
    private int? _startAt;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownPreviewViewModel"/> class.
    /// </summary>
    /// <param name="preferences">The editor's font and size, which the preview is set in.</param>
    /// <param name="time">The clock a change is waited for on.</param>
    public MarkdownPreviewViewModel(EditorPreferences preferences, TimeProvider time)
        : base(time)
        => Preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));

    /// <summary>
    /// Raised when a block should be brought to the top of the view: its index in <see cref="Blocks"/>.
    /// </summary>
    public event EventHandler<int>? BlockRequested;

    /// <summary>
    /// Gets the editor's font, which code is set in, and its size, which everything is measured from.
    /// </summary>
    public EditorPreferences Preferences { get; }

    /// <summary>
    /// Gets the blocks of the text, in order.
    /// </summary>
    public ObservableCollection<MarkdownBlockViewModel> Blocks { get; } = [];

    /// <summary>
    /// Has the view start at a place in the text, the next time it is filled: where the user is in the text is what they
    /// want to see of it.
    /// </summary>
    /// <param name="offset">The place, as an offset into the text.</param>
    public void StartAt(int offset) => _startAt = offset;

    /// <summary>
    /// Marks a task as done or to do, in the text: one character, and one undo step.
    /// </summary>
    /// <param name="block">The block the task is in.</param>
    /// <param name="distance">How far into the block its marker starts.</param>
    /// <param name="isDone">Whether the task is done.</param>
    /// <returns>
    /// Whether the text now says so. It does not when the marker is no longer there: the text changed since it was shown,
    /// and the preview is about to follow.
    /// </returns>
    public bool SetTask(MarkdownBlockViewModel block, int distance, bool isDone)
    {
        ArgumentNullException.ThrowIfNull(block);

        if ((Document is not { Document: { } text } document) || (_version is null) || !_version.BelongsToSameDocumentAs(text.Version))
        {
            return false;
        }

        // What was typed right before the marker since pushes it on.
        int offset = _version.MoveOffsetTo(text.Version, block.Start + distance, AnchorMovementType.AfterInsertion);

        if ((offset + MarkdownTask.Length) > text.TextLength)
        {
            return false;
        }

        if (MarkdownTask.IsDone(text.GetText(offset, MarkdownTask.Length)) is not { } wasDone)
        {
            return false;
        }

        if (wasDone != isDone)
        {
            document.ReplaceAsOwnStep(offset + MarkdownTask.MarkIndex, MarkdownTask.MarkOf(isDone).ToString());
        }

        return true;
    }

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
    protected override Func<ParsedMarkdown> Prepare(DocumentViewModel document)
    {
        ArgumentNullException.ThrowIfNull(document);

        ITextSource snapshot = document.Document.CreateSnapshot();

        return () => new ParsedMarkdown(
            snapshot.TextLength > MarkdownText.MaximumLength ? MarkdownText.TooLong : MarkdownText.Parse(snapshot.Text),
            snapshot.Version);
    }

    /// <inheritdoc />
    protected override void Apply(ParsedMarkdown result)
    {
        ArgumentNullException.ThrowIfNull(result);

        MarkdownText text = result.Text;
        (int leading, int trailing) = text.UnchangedSince(_text);
        IReadOnlyList<MarkdownBlock> blocks = text.Blocks;
        int changed = blocks.Count - leading - trailing;
        int stale = Blocks.Count - leading - trailing;

        // One for one first: a block changed in place leaves the list alone, and typing in a block is just that.
        for (int index = 0; index < changed; index++)
        {
            if (index < stale)
            {
                Blocks[leading + index].Block = blocks[leading + index];
            }
            else
            {
                Blocks.Insert(leading + index, new MarkdownBlockViewModel(blocks[leading + index]));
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

        _text = text;
        _version = result.Version;
        Message = text.Problem ?? (blocks.Count == 0 ? "There is nothing to preview yet." : null);

        if (_startAt is { } offset)
        {
            _startAt = null;
            BlockRequested?.Invoke(this, IndexAt(offset));
        }
    }

    /// <inheritdoc />
    protected override void Clear()
    {
        _text = MarkdownText.Empty;
        _version = null;
        Blocks.Clear();
    }

    // The last block to start at or before the offset: the one it is in, or the one before the gap it is in.
    private int IndexAt(int offset)
    {
        int index = 0;

        while ((index < Blocks.Count - 1) && (Blocks[index + 1].Start <= offset))
        {
            index++;
        }

        return index;
    }

    private static bool IsMarkdown(LanguageInfo language)
        => string.Equals(language.Id, MarkdownLanguageId, StringComparison.Ordinal);
}
