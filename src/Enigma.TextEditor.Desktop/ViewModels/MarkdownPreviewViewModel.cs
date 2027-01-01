using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using AvaloniaEdit.Document;
using CommunityToolkit.Mvvm.Input;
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

    // A link's address can be as long as its author likes; the status bar has one line.
    private const int MaximumShownLength = 120;

    private readonly ILinkLauncher _launcher;
    private readonly StatusMessages _status;

    private MarkdownText _text = MarkdownText.Empty;

    // The version of the document the blocks are of, which a place in them is carried on from.
    private ITextSourceVersion? _version;

    // Where in the text the view is to start once there is something in it.
    private int? _startAt;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownPreviewViewModel"/> class.
    /// </summary>
    /// <param name="preferences">The editor's font and size, which the preview is set in.</param>
    /// <param name="launcher">Opens the web pages and e-mail addresses the text links to.</param>
    /// <param name="status">Where it is said that a link was not opened.</param>
    /// <param name="time">The clock a change is waited for on.</param>
    public MarkdownPreviewViewModel(EditorPreferences preferences, ILinkLauncher launcher, StatusMessages status, TimeProvider time)
        : base(time)
    {
        Preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
        _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
        _status = status ?? throw new ArgumentNullException(nameof(status));

        FollowLinkCommand = new AsyncRelayCommand<string>(OnFollowLinkAsync);
    }

    /// <summary>
    /// Raised when a block should be brought to the top of the view.
    /// </summary>
    public event EventHandler<MarkdownBlockRequest>? BlockRequested;

    /// <summary>
    /// Raised once the blocks are those of the text as it now is.
    /// </summary>
    public event EventHandler? Refreshed;

    /// <summary>
    /// Raised when a link to a file was followed: the file's full path. The file exists.
    /// </summary>
    public event EventHandler<string>? FileRequested;

    /// <summary>
    /// Gets the command that goes where a link leads: its parameter is the link, as it is written.
    /// </summary>
    public AsyncRelayCommand<string> FollowLinkCommand { get; }

    /// <summary>
    /// Gets the folder of the document, which the paths in the text start from, or <see langword="null"/> while it is in
    /// none.
    /// </summary>
    public string? Folder { get; private set => SetProperty(ref field, value); }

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
    /// How far into the text a place in a block is.
    /// </summary>
    /// <param name="index">The block.</param>
    /// <param name="within">The place in it, from 0 at its start to 1 at the start of the next one.</param>
    /// <returns>The share of the text before it, from 0 to 1.</returns>
    /// <remarks>
    /// Counted in characters: known for every block, where its height is known only once it has been on screen.
    /// </remarks>
    public double ShareAt(int index, double within)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Blocks.Count);

        double place = StartOf(index) + (Math.Clamp(within, 0, 1) * (StartOf(index + 1) - StartOf(index)));

        return Math.Clamp((place - StartOf(0)) / Math.Max(1, StartOf(Blocks.Count) - StartOf(0)), 0, 1);
    }

    /// <summary>
    /// The place a share of the text leads to: <see cref="ShareAt"/> the other way round.
    /// </summary>
    /// <param name="share">The share, from 0 to 1.</param>
    /// <returns>The block, and the place in it, from 0 to 1; the first block when there is none.</returns>
    public (int Index, double Within) PlaceAt(double share)
    {
        if (Blocks.Count == 0)
        {
            return (0, 0);
        }

        double place = StartOf(0) + (Math.Clamp(share, 0, 1) * (StartOf(Blocks.Count) - StartOf(0)));
        int index = IndexAt((int)place);

        return (index, Math.Clamp((place - StartOf(index)) / Math.Max(1, StartOf(index + 1) - StartOf(index)), 0, 1));
    }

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
    protected override bool DependsOn(string? propertyName)
        => propertyName is nameof(DocumentViewModel.Language) or nameof(DocumentViewModel.FilePath);

    /// <inheritdoc />
    protected override Func<Task<ParsedMarkdown>> Prepare(DocumentViewModel document)
    {
        ArgumentNullException.ThrowIfNull(document);

        ITextSource snapshot = document.Document.CreateSnapshot();

        return () => Task.FromResult(new ParsedMarkdown(
            snapshot.TextLength > MarkdownText.MaximumLength ? MarkdownText.TooLong : MarkdownText.Parse(snapshot.Text),
            snapshot.Version));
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

        Folder = Path.GetDirectoryName(Document?.FilePath);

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
        Refreshed?.Invoke(this, EventArgs.Empty);

        if (_startAt is { } offset)
        {
            _startAt = null;
            BlockRequested?.Invoke(this, new MarkdownBlockRequest(IndexAt(offset), IsExact: false));
        }
    }

    /// <inheritdoc />
    protected override void Clear()
    {
        _text = MarkdownText.Empty;
        _version = null;
        Blocks.Clear();
    }

    private async Task OnFollowLinkAsync(string? url)
    {
        MarkdownLink link = MarkdownLink.Of(url);

        switch (link.Kind)
        {
            case MarkdownLinkKind.Web:
                if (!await _launcher.OpenAsync(new Uri(link.Target)))
                {
                    _status.Show($"The system could not open {Shown(link.Target)}");
                }

                break;

            case MarkdownLinkKind.Heading:
                FollowHeading(link.Target);
                break;

            case MarkdownLinkKind.File:
                await FollowFileAsync(link);
                break;

            default:
                _status.Show($"Not opened: {Shown(link.Target)} is not a web page, an e-mail address, a heading or a file");
                break;
        }
    }

    private void FollowHeading(string anchor)
    {
        // A link to nothing but '#' is one to the top, as on a web page.
        int? index = anchor.Length == 0 ? 0 : _text.IndexOfHeading(anchor);

        if (index is { } found)
        {
            BlockRequested?.Invoke(this, new MarkdownBlockRequest(found, IsExact: true));
        }
        else
        {
            _status.Show($"No heading here is #{Shown(anchor)}");
        }
    }

    private async Task FollowFileAsync(MarkdownLink link)
    {
        if (link.PathFrom(Folder) is not { } path)
        {
            _status.Show("Save this document first: the link starts from its folder");

            return;
        }

        // The disk can be a slow one.
        if (await Task.Run(() => File.Exists(path)))
        {
            FileRequested?.Invoke(this, path);
        }
        else
        {
            _status.Show($"There is no file {Shown(path)}");
        }
    }

    private static string Shown(string text) => text.Length <= MaximumShownLength ? text : $"{text[..MaximumShownLength]}…";

    // Where a block starts; past the last one, where that one ends.
    private int StartOf(int index)
        => index < Blocks.Count ? Blocks[index].Start : Blocks[^1].Start + Blocks[^1].Block.Source.Length;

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
