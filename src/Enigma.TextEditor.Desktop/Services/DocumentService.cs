using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaEdit.Document;
using Enigma.Configuration;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Files;
using Enigma.TextEditor.Core.Hex;
using Enigma.TextEditor.Core.Sessions;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.ViewModels;
using Microsoft.Extensions.Logging;

namespace Enigma.TextEditor.Desktop.Services;

/// <summary>
/// Reads and writes buffers through <see cref="DocumentFile"/>, keeping <see cref="DocumentRegistry"/>
/// the one place a file's buffer is found.
/// </summary>
public sealed class DocumentService : IDocumentService
{
    private const string NotOpened = "This file could not be opened";
    private const string NotSaved = "This file could not be saved";

    private readonly DocumentRegistry _registry;
    private readonly IFilePrompts _prompts;
    private readonly IMessageService _messages;
    private readonly IConfig<AppSettings> _settings;
    private readonly LanguageCatalog _languages;
    private readonly IBinaryFilePrompt _binary;
    private readonly IConfirmationPrompt _confirm;
    private readonly ILogger<DocumentService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentService"/> class.
    /// </summary>
    /// <param name="registry">The open buffers.</param>
    /// <param name="prompts">The open and save pickers.</param>
    /// <param name="messages">Where failures are reported.</param>
    /// <param name="settings">The defaults a new or inconclusive file gets.</param>
    /// <param name="languages">The language a file's name implies.</param>
    /// <param name="binary">Asks how to open a file that looks binary or is too large.</param>
    /// <param name="confirm">Asks before a save replaces what another program wrote meanwhile.</param>
    /// <param name="logger">Where failures are logged.</param>
    public DocumentService(
        DocumentRegistry registry,
        IFilePrompts prompts,
        IMessageService messages,
        IConfig<AppSettings> settings,
        LanguageCatalog languages,
        IBinaryFilePrompt binary,
        IConfirmationPrompt confirm,
        ILogger<DocumentService> logger)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _prompts = prompts ?? throw new ArgumentNullException(nameof(prompts));
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _languages = languages ?? throw new ArgumentNullException(nameof(languages));
        _binary = binary ?? throw new ArgumentNullException(nameof(binary));
        _confirm = confirm ?? throw new ArgumentNullException(nameof(confirm));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets the indentation a file gets when its own does not say, from the settings.
    /// </summary>
    private Indentation DefaultIndentation => _settings.Value.IndentWithTabs
        ? Indentation.Tabs(_settings.Value.IndentSize)
        : Indentation.Spaces(_settings.Value.IndentSize);

    /// <inheritdoc />
    public async Task<DocumentViewModel?> OpenAsync(string filePath, bool forceText = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (await ResolveAsync(filePath, NotOpened) is not { } fullPath)
        {
            return null;
        }

        if (_registry.Find(fullPath) is { } open)
        {
            return open;
        }

        // Already chosen: a file open in the hex viewer and not as text is shown there again, without
        // the question it was opened through.
        if (!forceText && (_registry.FindHex(fullPath) is { } hexOpen))
        {
            return hexOpen;
        }

        try
        {
            if (!forceText)
            {
                FileProbe probe = await DocumentFile.ProbeAsync(fullPath, cancellationToken);
                string name = Path.GetFileName(fullPath);

                if (probe.IsTooLargeForText)
                {
                    return await _binary.AskTooLargeAsync(name, HexDocument.FormatSize(probe.Length))
                        ? await OpenHexAsync(fullPath, cancellationToken)
                        : null;
                }

                if (probe.LooksBinary)
                {
                    switch (await _binary.AskBinaryAsync(name))
                    {
                        case BinaryFileChoice.Hex:
                            return await OpenHexAsync(fullPath, cancellationToken);

                        case BinaryFileChoice.Cancel:
                            return null;

                        default:
                            break;
                    }
                }
            }

            DocumentContent content = await DocumentFile.ReadAsync(fullPath, cancellationToken: cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            // Checked again after the await: the same file opened twice in quick succession — two
            // startup arguments naming it — must still end up as one buffer.
            if (_registry.Find(fullPath) is { } raced)
            {
                return raced;
            }

            Indentation indentation = IndentationDetector.Detect(content.Text, DefaultIndentation);

            DocumentViewModel document = new(fullPath, _registry.NextUntitledName(), content, indentation);
            document.DetectLanguage(_languages.ForFile(fullPath));

            return _registry.Add(document);
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            _logger.LogError(failure, "{FilePath} could not be opened.", fullPath);
            await _messages.ShowErrorAsync(NotOpened, Describe(fullPath, failure));

            return null;
        }
    }

    /// <inheritdoc />
    public async Task<DocumentViewModel?> OpenHexAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (await ResolveAsync(filePath, NotOpened) is not { } fullPath)
        {
            return null;
        }

        if (_registry.FindHex(fullPath) is { } open)
        {
            return open;
        }

        try
        {
            return await AddHexAsync(fullPath, cancellationToken);
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            _logger.LogError(failure, "{FilePath} could not be opened in the hex viewer.", fullPath);
            await _messages.ShowErrorAsync(NotOpened, Describe(fullPath, failure));

            return null;
        }
    }

    /// <inheritdoc />
    public async Task<DocumentViewModel?> RestoreAsync(SessionDocument saved, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(saved);

        Indentation indentation = saved.IndentWithTabs ? Indentation.Tabs(saved.IndentSize) : Indentation.Spaces(saved.IndentSize);

        if (saved.FilePath is not { } path)
        {
            return RestoreUntitled(saved, indentation);
        }

        try
        {
            if (saved.IsHex)
            {
                return _registry.FindHex(path) ?? await AddHexAsync(path, cancellationToken);
            }

            if (_registry.Find(path) is { } open)
            {
                return open;
            }

            if (saved.UnsavedText is { } kept)
            {
                return RestoreUnsaved(path, saved, kept, indentation);
            }

            // In the encoding the buffer had: a file reopened in another one comes back in it. A code page this
            // machine does not have is left to detection.
            DocumentContent content = await DocumentFile.ReadAsync(
                path,
                TextEncodings.ForCodePage(saved.CodePage, saved.ByteOrderMark),
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            // Checked again after the await, as an open is: one session never names a file twice, but a file can
            // arrive from elsewhere in the meantime.
            if (_registry.Find(path) is { } raced)
            {
                return raced;
            }

            DocumentViewModel document = new(path, _registry.NextUntitledName(), content, indentation);
            ApplyLanguage(document, saved.Language);

            return _registry.Add(document);
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            _logger.LogWarning(failure, "{FilePath} could not be restored from the previous session.", path);

            return null;
        }
    }

    /// <inheritdoc />
    public DocumentViewModel CreateUntitled()
        => _registry.CreateUntitled(TextFileFormat.Default.With(_settings.Value.DefaultLineEnding), DefaultIndentation);

    /// <inheritdoc />
    public DocumentViewModel CreateForMissingFile(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (_registry.Find(filePath) is { } open)
        {
            return open;
        }

        DocumentContent empty = new(string.Empty, TextFileFormat.Default.With(_settings.Value.DefaultLineEnding));

        DocumentViewModel document = new(Path.GetFullPath(filePath), _registry.NextUntitledName(), empty, DefaultIndentation);
        document.DetectLanguage(_languages.ForFile(filePath));

        return _registry.Add(document);
    }

    /// <inheritdoc />
    public Task<bool> SaveAsync(DocumentViewModel document)
    {
        ArgumentNullException.ThrowIfNull(document);

        // The hex view is read-only: there is nothing of its own to write.
        if (document.IsHex)
        {
            return Task.FromResult(false);
        }

        return document.FilePath is { } path ? WriteAsync(document, path, mayReplaceAnother: false) : SaveAsAsync(document);
    }

    /// <inheritdoc />
    public async Task<bool> SaveAsAsync(DocumentViewModel document, string? filePath = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.IsHex)
        {
            return false;
        }

        string? target = filePath ?? await _prompts.AskWhereToSaveAsync(
            document.Title,
            document.FilePath is { } current ? Path.GetDirectoryName(current) : null);

        if (target is null)
        {
            return false;
        }

        if (await ResolveAsync(target, NotSaved) is not { } fullPath)
        {
            return false;
        }

        if ((_registry.Find(fullPath) is { } other) && !ReferenceEquals(other, document))
        {
            await _messages.ShowErrorAsync(
                NotSaved,
                $"{Path.GetFileName(fullPath)} is open in another tab. Close it there first, or save under another name.");

            return false;
        }

        // The save picker asks about a file that is already there before it answers; a command that names one has not.
        return await WriteAsync(document, fullPath, mayReplaceAnother: filePath is null);
    }

    /// <inheritdoc />
    public async Task<bool> ReopenWithEncodingAsync(DocumentViewModel document, TextEncoding encoding, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(encoding);

        if (document.FilePath is not { } path)
        {
            return false;
        }

        try
        {
            ITextSourceVersion before = document.Document.Version;
            DocumentContent content = await DocumentFile.ReadAsync(path, encoding, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            // The caller asked about unsaved changes before the read, and a slow disk leaves time to type: what came
            // after that question was never asked about, and would be replaced along with the undo history.
            if (before.CompareAge(document.Document.Version) != 0)
            {
                await _messages.ShowErrorAsync(
                    "This file was not reopened",
                    $"The text of {Path.GetFileName(path)} changed while the file was being read. It was left as it is; reopen the file again to replace it.");

                return false;
            }

            document.ApplyReload(content);

            return true;
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            _logger.LogError(failure, "{FilePath} could not be reopened as {Encoding}.", path, encoding.Label);
            await _messages.ShowErrorAsync("This file could not be reopened", Describe(path, failure));

            return false;
        }
    }

    /// <inheritdoc />
    public Task<PathKind> ProbeAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(path);

        return Task.Run(() => File.Exists(path) ? PathKind.File : Directory.Exists(path) ? PathKind.Folder : PathKind.Missing, cancellationToken);
    }

    // Opening is one call to the system and cannot be cut short: abandoned meanwhile, its handle is let go.
    private async Task<DocumentViewModel> AddHexAsync(string fullPath, CancellationToken cancellationToken)
    {
        HexDocument hex = await Task.Run(() => HexDocument.Open(fullPath), cancellationToken);

        if (cancellationToken.IsCancellationRequested)
        {
            hex.Dispose();
            cancellationToken.ThrowIfCancellationRequested();
        }

        return AddHex(fullPath, hex);
    }

    // Checked again after the open, which ran away from the UI thread: the same file opened twice meanwhile must still
    // end up as one buffer, and the handle opened second is let go.
    private DocumentViewModel AddHex(string fullPath, HexDocument hex)
    {
        if (_registry.FindHex(fullPath) is { } raced)
        {
            hex.Dispose();

            return raced;
        }

        DocumentContent empty = new(string.Empty, TextFileFormat.Default);

        return _registry.Add(new DocumentViewModel(fullPath, _registry.NextUntitledName(), empty, Indentation.Default, hex));
    }

    private DocumentViewModel RestoreUntitled(SessionDocument saved, Indentation indentation)
    {
        // The name it had, unless an open buffer has taken it since — then the next free one.
        string name = _registry.Documents.Any(document => document.IsUntitled && (document.UntitledName == saved.UntitledName))
            ? _registry.NextUntitledName()
            : saved.UntitledName;

        DocumentViewModel document = new(null, name, new DocumentContent(saved.UnsavedText ?? string.Empty, FormatOf(saved)), indentation);
        ApplyLanguage(document, saved.Language);

        if (document.Document.TextLength > 0)
        {
            document.MarkRestoredUnsaved();
        }

        return _registry.Add(document);
    }

    // The text the session kept, not the file's: the file is not read at all, and need not exist. Its stamp comes back with
    // the text, so that a file changed while the editor was closed is asked about before it is replaced.
    private DocumentViewModel RestoreUnsaved(string path, SessionDocument saved, string text, Indentation indentation)
    {
        DocumentContent content = new(text, FormatOf(saved)) { Stamp = saved.DiskStamp };
        DocumentViewModel document = new(path, _registry.NextUntitledName(), content, indentation);
        ApplyLanguage(document, saved.Language);
        document.MarkRestoredUnsaved();

        return _registry.Add(document);
    }

    // How a kept buffer is written: its encoding, when this machine has it, else the default; its line endings.
    private static TextFileFormat FormatOf(SessionDocument saved)
        => TextEncodings.ForCodePage(saved.CodePage, saved.ByteOrderMark) is { } encoding
            ? TextFileFormat.Default.With(encoding).With(saved.LineEndings)
            : TextFileFormat.Default.With(saved.LineEndings);

    // The language the user chose, when the catalog still has it; otherwise the one the file's name implies.
    private void ApplyLanguage(DocumentViewModel document, string? chosen)
    {
        if ((chosen is not null) && (_languages.Find(chosen) is { } language))
        {
            document.ChooseLanguage(language);
        }
        else
        {
            document.DetectLanguage(_languages.ForFile(document.FilePath));
        }
    }

    // The path in full, or nothing for one that no file can have, once the user has been told.
    private async Task<string?> ResolveAsync(string filePath, string problem)
    {
        try
        {
            return Path.GetFullPath(filePath);
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            _logger.LogError(failure, "{FilePath} is not a path a file can have.", filePath);
            await _messages.ShowErrorAsync(problem, Describe(filePath, failure));

            return null;
        }
    }

    private static bool IsFileFailure(Exception failure)
        => failure is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException
            or UnrepresentableTextException;

    // Which file, and why it could not be read or written, for the user.
    private static string Describe(string fullPath, Exception failure)
        => $"{Path.GetFileName(fullPath)} — {FileFailure.Describe(failure)}";

    // Read on this thread: the document belongs to the thread that built it. The version is taken with the text, because a
    // keystroke can land while the write is in flight.
    private static (string Text, ITextSourceVersion Version, TextFileFormat Format) TakeText(DocumentViewModel document)
        => (document.Document.Text, document.Document.Version, document.Format);

    // Whether a save may replace what the file holds. Its own file is asked about when another program wrote it since the
    // buffer last read or wrote it, or when the buffer never did either; another one whenever it is there, unless the user
    // already agreed to that. A file that is gone is simply written anew.
    private async Task<bool> MayOverwriteAsync(DocumentViewModel document, string fullPath, bool mayReplaceAnother)
    {
        if (!string.Equals(document.FilePath, fullPath, FilePaths.Comparison))
        {
            return mayReplaceAnother
                || !await Task.Run(() => File.Exists(fullPath))
                || await _confirm.ConfirmAsync(
                    "This file already exists",
                    $"{Path.GetFileName(fullPath)} is another file than the one you are editing. "
                        + "Saving replaces what it holds with your text.",
                    "Overwrite");
        }

        FileStamp? known = document.DiskStamp;
        FileStamp? now = await Task.Run(() => DocumentFile.Stamp(fullPath));

        // Against the stamp as it is by now too: a save started just before this one may have finished meanwhile, or
        // still be writing, and what it wrote is no other program's.
        if ((now is null) || (now == known) || (now == document.DiskStamp) || document.IsBeingWritten)
        {
            return true;
        }

        if (known is null)
        {
            // A name that had no file when the buffer was made, or text kept by a session older than the stamp in it.
            return await _confirm.ConfirmAsync(
                "This file already exists",
                $"What {Path.GetFileName(fullPath)} holds now was never read into this tab. Saving replaces it with your text.",
                "Overwrite");
        }

        return await _confirm.ConfirmAsync(
            "This file has changed on disk",
            $"{Path.GetFileName(fullPath)} was changed by another program after it was read. "
                + "Saving replaces what it holds now with your text.",
            "Overwrite");
    }

    private async Task<bool> WriteAsync(DocumentViewModel document, string fullPath, bool mayReplaceAnother)
    {
        try
        {
            // Taken first: what is saved is the text as it was when the save was asked for, whatever is typed while the
            // disk is looked at.
            (string text, ITextSourceVersion written, TextFileFormat format) = TakeText(document);

            if (!await MayOverwriteAsync(document, fullPath, mayReplaceAnother))
            {
                return false;
            }

            // Except that a buffer with no unsaved changes may have taken its file's new text meanwhile — under the
            // question, for as long as it was up. Nothing was typed into it: what it shows is what is saved.
            if (!document.IsDirty)
            {
                (text, written, format) = TakeText(document);
            }

            // The encoding and every touch of the disk away from the UI thread: a large file, or a slow or
            // disconnected network path, must not stop the window while it is written. The stamp is the file's as this
            // save left it, so that the save is not taken for another program's change — nor is it while it is written.
            FileStamp? stamp;
            document.BeginWrite();

            try
            {
                stamp = await Task.Run(async () =>
                {
                    await DocumentFile.WriteAsync(fullPath, text, format);

                    return DocumentFile.Stamp(fullPath);
                });
            }
            finally
            {
                document.EndWrite();
            }

            document.MarkSaved(fullPath, written, format, stamp);

            // A Save As to another extension changes what the file is, unless the user said otherwise.
            document.DetectLanguage(_languages.ForFile(fullPath));

            return true;
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            _logger.LogError(failure, "{FilePath} could not be written.", fullPath);
            await _messages.ShowErrorAsync(NotSaved, Describe(fullPath, failure));

            return false;
        }
    }
}
