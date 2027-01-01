using System;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.TextEditor.Core.Hex;
using Enigma.TextEditor.Desktop.Services;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// What a hex view shows: some bytes, the row it is on and the bytes selected in it.
/// </summary>
/// <remarks>
/// A tab has one over its file, and the panel on the right has one over the bytes of the active document. Neither is
/// known here, so that a view never depends on where its bytes come from.
/// </remarks>
public sealed class HexViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HexViewModel"/> class.
    /// </summary>
    /// <param name="document">The bytes to show, or <see langword="null"/> for none. They stay the caller's to dispose.</param>
    public HexViewModel(HexDocument? document = null) => Document = document;

    /// <summary>
    /// Raised before <see cref="Document"/> is replaced by <see cref="Replace"/>, for a view to note where it is scrolled to.
    /// </summary>
    public event EventHandler? Replacing;

    /// <summary>
    /// Raised once <see cref="Replace"/> is over.
    /// </summary>
    public event EventHandler? Replaced;

    /// <summary>
    /// Gets the bytes shown, or <see langword="null"/> for none.
    /// </summary>
    public HexDocument? Document { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets the current row, counted from zero; -1 for none.
    /// </summary>
    public int Row { get; set => SetProperty(ref field, value); } = -1;

    /// <summary>
    /// Gets or sets the bytes selected; <see langword="null"/> before any are.
    /// </summary>
    /// <remarks>
    /// Not kept in the session: a selection is made to be copied, not to be come back to.
    /// </remarks>
    public HexSelection? Selection { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Shows other bytes at the same place: a newer version of those shown.
    /// </summary>
    /// <param name="document">The bytes.</param>
    /// <remarks>
    /// The row and the selection stay, cut to the new length. Another document is not a newer version: it starts from
    /// <see cref="Clear"/>.
    /// </remarks>
    public void Replace(HexDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        int row = Row;
        HexSelection? selection = Selection;
        long length = document.Length;

        Replacing?.Invoke(this, EventArgs.Empty);

        // A list whose rows are replaced drops its current one, and says so here.
        Document = document;
        Row = Math.Min(row, document.Rows.Count - 1);
        Selection = (selection is { } kept) && (kept.Start < length)
            ? new HexSelection(Math.Min(kept.Anchor, length - 1), Math.Min(kept.Active, length - 1), kept.Column)
            : null;

        Replaced?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Shows nothing, and forgets the place.
    /// </summary>
    public void Clear()
    {
        Document = null;
        Row = -1;
        Selection = null;
    }

    /// <summary>
    /// The selected bytes as one of the hex view's columns shows them, for the clipboard.
    /// </summary>
    /// <param name="format">The column whose form the bytes take: hex pairs, or characters.</param>
    /// <returns>
    /// The text; or, past <see cref="HexDocument.MaxCopyBytes"/> or when the bytes cannot be read, the reason for the
    /// status line; or nothing, with no selection or no document.
    /// </returns>
    /// <remarks>
    /// The bytes are read from their source when copied, up to the limit — a selection can reach across gigabytes, and its
    /// text is built whole before the clipboard takes it — and on the thread pool, with the formatting: a megabyte from a
    /// slow or remote disk must not stall the window. <see cref="HexDocument.Read"/> reads at an offset, so the rows
    /// painted meanwhile do not mind; a tab closed meanwhile is a message, not a failure.
    /// </remarks>
    public async Task<HexCopyResult> CopySelectionAsync(HexColumn format)
    {
        if ((Selection is not { } selection) || (Document is not { } hex))
        {
            return HexCopyResult.Nothing;
        }

        if (selection.Length > HexDocument.MaxCopyBytes)
        {
            return HexCopyResult.Refused(
                $"The selection is too large to copy as {(format == HexColumn.Hex ? "hex" : "text")}: "
                + $"the limit is {HexDocument.FormatSize(HexDocument.MaxCopyBytes)}");
        }

        try
        {
            return HexCopyResult.Copied(await Task.Run(() =>
            {
                byte[] bytes = hex.Read(selection.Start, (int)selection.Length);

                return format == HexColumn.Hex ? HexFormatter.FormatHexString(bytes) : HexFormatter.FormatText(bytes);
            }));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ObjectDisposedException)
        {
            return HexCopyResult.Refused($"Could not read the selection: {FileFailure.Describe(exception)}");
        }
    }

    /// <summary>
    /// The first and last addresses of the selected bytes, for the clipboard.
    /// </summary>
    /// <returns>The range; nothing with no selection or no document.</returns>
    public HexCopyResult CopyRange()
        => (Selection is { } selection) && (Document is { } hex)
            ? HexCopyResult.Copied(HexFormatter.FormatAddressRange(selection.Start, selection.End, hex.OffsetDigits))
            : HexCopyResult.Nothing;
}
