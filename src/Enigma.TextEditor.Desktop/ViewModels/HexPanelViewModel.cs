using System;
using System.IO;
using System.Threading.Tasks;
using AvaloniaEdit.Document;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Hex;
using Enigma.TextEditor.Desktop.Services;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// The active document, shown as its bytes: its file's when nothing is unsaved, and those a save would write otherwise.
/// </summary>
/// <remarks>
/// <para>
/// The file's own bytes rather than the text encoded again, because the two can differ: a file with both kinds of line
/// endings is written with one. The file is read whole and closed again, since a file held open could not be replaced by
/// a save on Windows. No text document is larger than <see cref="DocumentFile.MaximumBytes"/>.
/// </para>
/// </remarks>
/// <param name="preferences">The editor's font and size, which the rows are set in.</param>
/// <param name="time">The clock a change is waited for on.</param>
public sealed class HexPanelViewModel(EditorPreferences preferences, TimeProvider time) : DocumentPanelViewModel<DocumentBytes>(time)
{
    /// <summary>
    /// Gets the editor's font and its size.
    /// </summary>
    public EditorPreferences Preferences { get; } = preferences ?? throw new ArgumentNullException(nameof(preferences));

    /// <summary>
    /// Gets the bytes and the place in them.
    /// </summary>
    public HexViewModel Hex { get; } = new();

    /// <summary>
    /// Gets what the bytes are and how many: <c>On disk, 1.5 KB</c>. Empty when none are shown.
    /// </summary>
    public string Caption { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Whether a document's bytes can be shown.
    /// </summary>
    /// <param name="document">The document, or <see langword="null"/> for none.</param>
    /// <returns>Whether they can. Those of a hex tab are on show there already.</returns>
    public static bool CanShow(DocumentViewModel? document) => document is { IsHex: false };

    /// <inheritdoc />
    protected override string? RefusalOf(DocumentViewModel? document)
        => document switch
        {
            null => "No document is open.",
            _ when CanShow(document) => null,
            _ => "This tab already shows the bytes of its file.",
        };

    /// <inheritdoc />
    protected override bool DependsOn(string? propertyName)
        => propertyName
            is nameof(DocumentViewModel.Format)
            or nameof(DocumentViewModel.FilePath)
            or nameof(DocumentViewModel.DiskStamp)
            or nameof(DocumentViewModel.IsDirty);

    /// <inheritdoc />
    protected override Func<Task<DocumentBytes>> Prepare(DocumentViewModel document)
    {
        ArgumentNullException.ThrowIfNull(document);

        // Without a stamp the file has never been there: a name given on the command line, for a file to come.
        if (document is { FilePath: { } path, IsDirty: false, DiskStamp: not null })
        {
            return () => ReadAsync(path);
        }

        ITextSource snapshot = document.Document.CreateSnapshot();
        TextFileFormat format = document.Format;

        return () => Task.FromResult(Encode(snapshot, format));
    }

    /// <inheritdoc />
    /// <remarks>
    /// The last bytes stay under a problem, out of sight: the view is back at the same place once it is solved.
    /// </remarks>
    protected override void Apply(DocumentBytes result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.Problem is null)
        {
            Hex.Replace(new HexDocument(new MemoryByteSource(result.Bytes)));
        }

        Caption = result.Problem is null
            ? $"{(result.IsOnDisk ? "On disk" : "Not saved yet")}, {HexDocument.FormatSize(result.Bytes.Length)}"
            : string.Empty;
        Message = result.Problem ?? (result.Bytes.Length == 0 ? "This document is empty: it has no bytes." : null);
    }

    /// <inheritdoc />
    protected override void Clear()
    {
        Hex.Clear();
        Caption = string.Empty;
    }

    private static async Task<DocumentBytes> ReadAsync(string path)
    {
        try
        {
            return new DocumentBytes(await DocumentFile.ReadBytesAsync(path), IsOnDisk: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new DocumentBytes([], IsOnDisk: true, $"The file could not be read. {FileFailure.Describe(exception)}");
        }
    }

    private static DocumentBytes Encode(ITextSource text, TextFileFormat format)
    {
        try
        {
            return new DocumentBytes(DocumentFile.Encode(text.Text, format), IsOnDisk: false);
        }
        catch (UnrepresentableTextException exception)
        {
            return new DocumentBytes([], IsOnDisk: false, exception.Message);
        }
    }
}
