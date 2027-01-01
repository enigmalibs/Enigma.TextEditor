using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using AvaloniaEdit.Document;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Hex;
using Enigma.TextEditor.Core.Sessions;
using Enigma.TextEditor.Desktop.Services;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// One open buffer: the text of a file — or of a file not saved yet — and how it is to be written.
/// </summary>
/// <remarks>
/// <para>
/// A buffer, not a tab. The same buffer can be shown by several tabs, in several panes, at once —
/// Vim's buffers, and the reason an edit in one split appears in the other. What differs between those
/// tabs (where the caret is, how far the view is scrolled) lives on <see cref="EditorTabViewModel"/>.
/// </para>
/// <para>
/// The text is held with line feeds alone; <see cref="Format"/> says what the file used, and a save
/// writes it that way again (see <see cref="DocumentFile"/>).
/// </para>
/// </remarks>
public sealed class DocumentViewModel : ObservableObject
{
    private bool _replacing;
    private bool _editedSinceSave;

    // A count, not a flag: a second Ctrl+S can start before the first save is done.
    private int _writes;

    // A change of encoding or line endings: nothing in the text moved, so the undo stack cannot say the
    // buffer differs from its file, and this does until the next save.
    private bool _formatChanged;

    // Text a saved session kept that the file does not have: no undo step says so — the history did not survive the
    // restart — so this does, until the next save or reload.
    private bool _restoredChanges;

    // Who this buffer is among a session's unsaved-text files while it is open, and the version of its text the last
    // capture named: the file is "<key>-<generation>.txt", and the generation moves on only when the text has.
    private readonly string _sessionTextKey = Guid.NewGuid().ToString("N");
    private ITextSourceVersion? _sessionTextVersion;
    private int _sessionTextGeneration;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentViewModel"/> class.
    /// </summary>
    /// <param name="filePath">The file the buffer belongs to, or <see langword="null"/> for an untitled one.</param>
    /// <param name="untitledName">The name an untitled buffer is shown by; ignored when there is a file.</param>
    /// <param name="content">The text and how it was stored.</param>
    /// <param name="indentation">How the text is indented.</param>
    /// <param name="hex">
    /// The file's bytes when the buffer is the hex view of it: read-only, never dirty, and its text
    /// empty. <see langword="null"/> for a text buffer.
    /// </param>
    public DocumentViewModel(string? filePath, string untitledName, DocumentContent content, Indentation indentation, HexDocument? hex = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(untitledName);

        FilePath = filePath is null ? null : Path.GetFullPath(filePath);
        UntitledName = untitledName;
        Format = content.Format;
        FileFormat = content.Format;
        DiskStamp = content.Stamp;
        Indentation = indentation;
        Hex = hex;

        Document = new TextDocument(content.Text);
        Document.UndoStack.PropertyChanged += OnUndoStackPropertyChanged;
        Document.TextChanged += OnTextChanged;
    }

    /// <summary>
    /// Raised by <see cref="ApplyReload"/> before it replaces the text and clears the undo history.
    /// </summary>
    /// <remarks>
    /// For the view showing the buffer: vim's insert session holds an undo group open on this
    /// document, and the undo stack refuses to be cleared inside one, so the session has to be closed
    /// before the reload goes ahead.
    /// </remarks>
    public event EventHandler? Reloading;

    /// <summary>
    /// Raised by <see cref="ApplyDiskChange"/> before the text changes and the undo history is cleared.
    /// </summary>
    /// <remarks>
    /// For the views showing the buffer: the text, the caret and the scroll are still as they were, which is when a
    /// view can tell whether it was at the end. A view that holds an undo group open on the document — vim's insert
    /// session — closes it here, as for <see cref="Reloading"/>.
    /// </remarks>
    public event EventHandler<DiskRefreshEventArgs>? Refreshing;

    /// <summary>
    /// Raised by <see cref="ApplyDiskChange"/> once the text is the file's.
    /// </summary>
    public event EventHandler<DiskRefreshEventArgs>? Refreshed;

    /// <summary>
    /// Raised before and after <see cref="ReplaceAsOwnStep"/> changes the text.
    /// </summary>
    /// <remarks>
    /// For the views showing the buffer: one that holds an undo group open on the document — vim's insert session — ends
    /// it and starts another, so that the change is not taken back with what was being typed.
    /// </remarks>
    public event EventHandler? UndoStepBreaking;

    /// <summary>
    /// Gets the text.
    /// </summary>
    public TextDocument Document { get; }

    /// <summary>
    /// Gets the full path of the file, or <see langword="null"/> for a buffer never saved.
    /// </summary>
    public string? FilePath
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(Title));
                OnPropertyChanged(nameof(ToolTip));
                OnPropertyChanged(nameof(IsUntitled));
            }
        }
    }

    /// <summary>
    /// Gets the name the buffer goes by while it has no file — <c>Untitled-1</c>.
    /// </summary>
    public string UntitledName { get; }

    /// <summary>
    /// Gets a value indicating whether the buffer has never been saved to a file.
    /// </summary>
    public bool IsUntitled => FilePath is null;

    /// <summary>
    /// Gets the name a tab shows: the file's name, or the untitled name — and for the hex view of a
    /// file, the file's name marked as such, since the same file can be open as text too.
    /// </summary>
    public string Title => FilePath is null
        ? UntitledName
        : IsHex ? $"{Path.GetFileName(FilePath)} (hex)" : Path.GetFileName(FilePath);

    /// <summary>
    /// Gets the file's bytes when this is the hex view of a file, or <see langword="null"/> for text.
    /// </summary>
    public HexDocument? Hex { get; }

    /// <summary>
    /// Gets a value indicating whether this is the read-only hex view of a file.
    /// </summary>
    public bool IsHex => Hex is not null;

    /// <summary>
    /// Gets what hovering a tab shows: the full path, or the untitled name.
    /// </summary>
    public string ToolTip => FilePath ?? UntitledName;

    /// <summary>
    /// Gets how the text is written: encoding, byte-order mark and line terminator.
    /// </summary>
    public TextFileFormat Format
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(Encoding));
            }
        }
    }

    /// <summary>
    /// Gets how the file itself is written, as it was last read or saved: <see cref="Format"/> without a change of
    /// encoding or line endings the next save has still to make.
    /// </summary>
    /// <remarks>
    /// What a session stores for a buffer whose unsaved changes are not kept: the file is read again in its own
    /// encoding, not in one it was never written in.
    /// </remarks>
    public TextFileFormat FileFormat { get; private set; }

    /// <summary>
    /// Gets the file's stamp as the buffer last read or wrote it, or <see langword="null"/> when it never did: an
    /// untitled buffer, a file that does not exist yet, text a session kept.
    /// </summary>
    public FileStamp? DiskStamp { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets a value indicating whether the file changed while the buffer had unsaved changes, so that the
    /// buffer was left as it is.
    /// </summary>
    /// <remarks>
    /// Set by what watches the file. Reading the file again, or writing it, clears it.
    /// </remarks>
    public bool IsChangedOnDisk { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether a save is writing the file now: what the disk holds meanwhile is the save's own
    /// doing, perhaps half done, and not another program's change.
    /// </summary>
    public bool IsBeingWritten => _writes > 0;

    /// <summary>
    /// Gets the encoding the buffer is written in, as the status bar and the pickers name it.
    /// </summary>
    public TextEncoding Encoding => TextEncodings.For(Format);

    /// <summary>
    /// Gets or sets how the text is indented, which is what a Tab key and Vim's shifts insert.
    /// </summary>
    public Indentation Indentation { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the language the buffer is coloured as.
    /// </summary>
    public LanguageInfo Language { get; private set => SetProperty(ref field, value); } = LanguageInfo.PlainText;

    /// <summary>
    /// Gets a value indicating whether the user chose the language, which a later rename then leaves
    /// alone.
    /// </summary>
    public bool IsLanguageChosen { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the buffer holds something its file does not.
    /// </summary>
    public bool IsDirty { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Sets the language the user picked, for as long as the buffer is open.
    /// </summary>
    /// <param name="language">The language.</param>
    public void ChooseLanguage(LanguageInfo language)
    {
        ArgumentNullException.ThrowIfNull(language);

        IsLanguageChosen = true;
        Language = language;
    }

    /// <summary>
    /// Sets the language the file's name implies, unless the user chose one.
    /// </summary>
    /// <param name="language">The language for the file's name.</param>
    public void DetectLanguage(LanguageInfo language)
    {
        ArgumentNullException.ThrowIfNull(language);

        if (!IsLanguageChosen)
        {
            Language = language;
        }
    }

    /// <summary>
    /// Converts the buffer to another encoding: written in it by the next save, which the buffer now
    /// has pending.
    /// </summary>
    /// <param name="encoding">The encoding, with its byte-order mark rule.</param>
    public void ChangeEncoding(TextEncoding encoding)
    {
        ArgumentNullException.ThrowIfNull(encoding);

        ChangeFormat(Format.With(encoding));
    }

    /// <summary>
    /// Switches the buffer to other line endings: written with them by the next save, which the
    /// buffer now has pending.
    /// </summary>
    /// <param name="lineEndings">The line terminator.</param>
    public void ChangeLineEndings(LineEndingStyle lineEndings) => ChangeFormat(Format.With(lineEndings));

    /// <summary>
    /// Follows its file to where it was renamed or moved: the path changes, the text and its unsaved changes do not.
    /// </summary>
    /// <param name="filePath">The file's new path.</param>
    /// <exception cref="InvalidOperationException">The buffer has no file.</exception>
    public void Relocate(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (FilePath is null)
        {
            throw new InvalidOperationException("An untitled buffer has no file to follow.");
        }

        FilePath = Path.GetFullPath(filePath);
    }

    /// <summary>
    /// Records that a save starts writing the file. Paired with <see cref="EndWrite"/>, whatever becomes of the save.
    /// </summary>
    public void BeginWrite() => _writes++;

    /// <summary>
    /// Records that the save is done with the file.
    /// </summary>
    public void EndWrite() => _writes--;

    /// <summary>
    /// Records that the buffer was written to a file.
    /// </summary>
    /// <param name="filePath">Where it was written, which becomes its file.</param>
    /// <param name="written">The version of the text that was written.</param>
    /// <param name="writtenFormat">The format it was written in, or <see langword="null"/> for the current one.</param>
    /// <param name="diskStamp">The file's stamp once written, or <see langword="null"/> when it is not known.</param>
    /// <remarks>
    /// The version travels with the write because the write is awaited: a keystroke landing while it is
    /// in flight is not in the file, and must leave the buffer dirty.
    /// </remarks>
    public void MarkSaved(
        string filePath,
        ITextSourceVersion written,
        TextFileFormat? writtenFormat = null,
        FileStamp? diskStamp = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(written);

        FilePath = Path.GetFullPath(filePath);
        FileFormat = writtenFormat ?? Format;
        DiskStamp = diskStamp;
        IsChangedOnDisk = false;

        // The format is the one written: a change made while the save was in flight is not in the
        // file, and stays pending.
        if ((writtenFormat is null) || ReferenceEquals(writtenFormat, Format))
        {
            _formatChanged = false;
        }

        if (written.CompareAge(Document.Version) != 0)
        {
            return;
        }

        Document.UndoStack.MarkAsOriginalFile();
        _restoredChanges = false;
        IsDirty = _formatChanged;
        _editedSinceSave = false;
    }

    /// <summary>
    /// Replaces the whole text with what was just read from the file, as a fresh start.
    /// </summary>
    /// <param name="content">The text and format read.</param>
    /// <remarks>
    /// The undo history goes with it: undoing across a reload would mix two readings of the file.
    /// </remarks>
    public void ApplyReload(DocumentContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        Reloading?.Invoke(this, EventArgs.Empty);

        AdoptFile(content);
        ReplaceText(() => Document.Text = content.Text);
    }

    /// <summary>
    /// Changes characters of the text from outside its editors, as one undo step: what the side panel does.
    /// </summary>
    /// <param name="offset">Where the change starts.</param>
    /// <param name="text">The new characters, which take the place of as many.</param>
    /// <remarks>As many characters come in as go out, so a caret and a selection stay on the characters they are on.</remarks>
    public void ReplaceAsOwnStep(int offset, string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);

        UndoStepBreaking?.Invoke(this, EventArgs.Empty);

        try
        {
            Document.Replace(offset, text.Length, text, OffsetChangeMappingType.CharacterReplace);
        }
        finally
        {
            UndoStepBreaking?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Takes a change another program made to the file, in place: only the run of the text that differs is replaced,
    /// so that a caret, a selection and a scroll position elsewhere in it stay where they are.
    /// </summary>
    /// <param name="content">The text and format just read from the file.</param>
    /// <param name="change">What turns the buffer's text into <paramref name="content"/>'s.</param>
    /// <exception cref="InvalidOperationException">The buffer has unsaved changes, which are never replaced.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="change"/> reaches outside the text.</exception>
    /// <remarks>
    /// The undo history goes with the old text, as for <see cref="ApplyReload"/>. A change that leaves the text as it
    /// is — the file was written again as it was, or with other line endings — keeps it, and raises no event.
    /// </remarks>
    public void ApplyDiskChange(DocumentContent content, TextSplice change)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (IsDirty)
        {
            throw new InvalidOperationException("A buffer with unsaved changes does not take its file's text.");
        }

        if ((change.Offset < 0) || (change.RemovalLength < 0) || (change.Offset + change.RemovalLength > Document.TextLength))
        {
            throw new ArgumentOutOfRangeException(nameof(change), change, "The change reaches outside the text.");
        }

        if (change.IsEmpty)
        {
            AdoptFile(content);

            return;
        }

        DiskRefreshEventArgs refresh = new(change);
        Refreshing?.Invoke(this, refresh);

        AdoptFile(content);
        ReplaceText(() => Document.Replace(change.Offset, change.RemovalLength, change.Inserted));

        Refreshed?.Invoke(this, refresh);
    }

    // How the file is stored, and what it looked like, as it was just read.
    private void AdoptFile(DocumentContent content)
    {
        Format = content.Format;
        FileFormat = content.Format;
        DiskStamp = content.Stamp;
        IsChangedOnDisk = false;
    }

    // Puts the file's text in, as a fresh start: nothing to undo, and nothing unsaved.
    private void ReplaceText(Action replace)
    {
        _replacing = true;

        try
        {
            replace();
        }
        finally
        {
            _replacing = false;
        }

        Document.UndoStack.ClearAll();
        Document.UndoStack.MarkAsOriginalFile();
        _formatChanged = false;
        _restoredChanges = false;
        IsDirty = false;
        _editedSinceSave = false;
    }

    /// <summary>
    /// Records that the buffer holds changes its file does not — text a saved session kept — so that it shows as
    /// unsaved until it is saved or read again.
    /// </summary>
    /// <remarks>
    /// The undo history did not survive the restart, so undoing cannot reach the file's text, and nothing undone
    /// clears the mark: only a save or a reload does.
    /// </remarks>
    public void MarkRestoredUnsaved()
    {
        _restoredChanges = true;
        IsDirty = true;
    }

    /// <summary>
    /// Describes the buffer for a saved session: its file, how it is written and indented, the language the user
    /// chose for it — and, when its unsaved changes are kept, the file its text is kept in.
    /// </summary>
    /// <param name="keepUnsaved">
    /// Whether changes the file does not have are kept: the text of a buffer with unsaved changes, or of an untitled
    /// buffer that has any. Without it, a file is read again when the session is restored.
    /// </param>
    /// <returns>The buffer's entry, and — when its text is kept — the text to write beside the session.</returns>
    /// <remarks>
    /// <para>
    /// Text that is kept is stored with the format it will be saved in, a change still waiting for a save included.
    /// Otherwise the file's own format is stored: the changes are not kept, so the file comes back as it is on disk.
    /// An untitled buffer has no file, and keeps the format it was given.
    /// </para>
    /// <para>
    /// The text is never copied here. Its file is named after this buffer and the version of its text, so an unchanged
    /// buffer names the file already written and nothing about it is written again; the text handed over is an
    /// immutable snapshot of the document — its rope, shared rather than copied — written out away from the UI thread,
    /// and only when its file is not on the disk yet.
    /// </para>
    /// </remarks>
    public (SessionDocument Document, SessionText? Text) ToSession(bool keepUnsaved = false)
    {
        bool keepsText = keepUnsaved && !IsHex && (IsUntitled ? Document.TextLength > 0 : IsDirty);
        TextFileFormat format = keepsText || IsUntitled ? Format : FileFormat;
        SessionText? text = keepsText ? CaptureText() : null;

        SessionDocument document = new(
            FilePath,
            UntitledName,
            IsHex,
            format.Encoding.CodePage,
            format.HasByteOrderMark,
            format.LineEndings,
            Indentation.UseTabs,
            Indentation.Size,
            IsLanguageChosen ? Language.Id : null,
            UnsavedTextFile: text?.FileName,
            DiskStamp: keepsText ? DiskStamp : null);

        return (document, text);
    }

    // The text as it stands, under a name that changes when the text does and only then.
    private SessionText CaptureText()
    {
        ITextSourceVersion version = Document.Version;

        if ((_sessionTextVersion is not { } last) || !last.BelongsToSameDocumentAs(version) || (last.CompareAge(version) != 0))
        {
            _sessionTextGeneration++;
            _sessionTextVersion = version;
        }

        ITextSource snapshot = Document.CreateSnapshot();

        return new SessionText(
            string.Create(CultureInfo.InvariantCulture, $"{_sessionTextKey}-{_sessionTextGeneration}.txt"),
            snapshot.WriteTextTo);
    }

    private void ChangeFormat(TextFileFormat format)
    {
        // A hex buffer has no text to write: its format is not something it can change.
        if (IsHex)
        {
            return;
        }

        if ((format.Encoding.CodePage == Format.Encoding.CodePage)
            && (format.HasByteOrderMark == Format.HasByteOrderMark)
            && (format.LineEndings == Format.LineEndings))
        {
            return;
        }

        Format = format;
        _formatChanged = true;
        IsDirty = true;
    }

    // What clears the flag when the buffer is undone back to the saved state, and the one place the
    // stack has to be corrected: a group closing over a save made inside it — a ':w' typed during a
    // Vim insert session's group — reports "modified" for text that is exactly what was written.
    private void OnUndoStackPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(UndoStack.IsOriginalFile))
        {
            return;
        }

        if (!Document.UndoStack.IsOriginalFile && !_editedSinceSave)
        {
            Document.UndoStack.MarkAsOriginalFile();

            return;
        }

        IsDirty = !Document.UndoStack.IsOriginalFile || _formatChanged || _restoredChanges;
    }

    // Set on the first keystroke rather than waiting for the undo stack, which cannot say anything
    // while a group is still open — so the dirty dot appears as soon as an insert session types.
    private void OnTextChanged(object? sender, EventArgs e)
    {
        if (!_replacing)
        {
            IsDirty = true;
        }

        _editedSinceSave = true;
    }
}
