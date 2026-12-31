using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaEdit.Document;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Files;
using Enigma.TextEditor.Desktop.Extensions;
using Enigma.TextEditor.Desktop.ViewModels;
using Microsoft.Extensions.Logging;

namespace Enigma.TextEditor.Desktop.Services;

/// <summary>
/// Follows the open files while the editor runs: a file another program writes is shown as it now is, without being
/// asked (FEATURE-594A).
/// </summary>
/// <remarks>
/// <para>
/// Every <see cref="Interval"/> the stamp of each open text file — its size and when it was last written — is compared
/// with the one its buffer last read or wrote. Asked by path rather than announced by the system: a log its writer keeps
/// open is only announced on Windows once it is closed, and a network folder often announces nothing. Only a file whose
/// stamp changed is read, whole, in the buffer's own encoding; the disk is never touched on the UI thread.
/// </para>
/// <para>
/// What was read goes into the buffer in place (<see cref="DocumentViewModel.ApplyDiskChange"/>), unless the buffer has
/// changed meanwhile. Unsaved changes are never replaced: the buffer is marked
/// (<see cref="DocumentViewModel.IsChangedOnDisk"/>), the status line says so once, and the file is taken as soon as the
/// buffer is clean again.
/// </para>
/// <para>
/// A file that is gone leaves its buffer as it is, and is followed again if it comes back — a log that is rotated. One
/// that cannot be read — locked, or grown too large — is said once, and tried again when it next changes.
/// </para>
/// </remarks>
public sealed class DiskChangeWatcher : IDisposable
{
    private readonly DocumentRegistry _registry;
    private readonly StatusMessages _status;
    private readonly TimeProvider _time;
    private readonly ILogger<DiskChangeWatcher> _logger;

    // Cancelled once, by the stop: what is being read is let go of, and nothing read is applied any more.
    private readonly CancellationTokenSource _stopping = new();

    // UI thread. The buffers whose file is being looked at, so that a slow disk gets one question at a time; and the
    // stamps at which a file could not be read, so that it is not tried, and reported, at every tick.
    private readonly HashSet<DocumentViewModel> _checking = [];
    private readonly Dictionary<DocumentViewModel, FileStamp> _unreadable = [];
    private SynchronizationContext? _uiThread;
    private ITimer? _timer;

    // Set by the timer, cleared by the tick it posted: a UI thread busy for longer than the interval gets one tick, not
    // a queue of them.
    private int _tickPosted;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiskChangeWatcher"/> class.
    /// </summary>
    /// <param name="registry">The open buffers.</param>
    /// <param name="status">Where a change that was not taken is said.</param>
    /// <param name="time">The clock the interval is counted on.</param>
    /// <param name="logger">Where the start, and the files that could not be read again, are noted.</param>
    public DiskChangeWatcher(DocumentRegistry registry, StatusMessages status, TimeProvider time, ILogger<DiskChangeWatcher> logger)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    // What a look at a file found.
    private enum FindingKind
    {
        // As the buffer knows it — or as it was when it could not be read.
        Unchanged,

        // Gone, or out of reach.
        Missing,

        // Written since, under a buffer with unsaved changes. It was not read.
        ChangedUnderEdits,

        // Written since, and read.
        Read,

        // Written since, and could not be read.
        Unreadable,
    }

    /// <summary>
    /// Gets how often the open files are looked at.
    /// </summary>
    public static TimeSpan Interval { get; } = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// Gets a value indicating whether the open files are being followed: started, and not stopped.
    /// </summary>
    public bool IsRunning => _timer is not null;

    private bool IsStopped => _stopping.IsCancellationRequested;

    /// <summary>
    /// Starts following the open files, every <see cref="Interval"/>. On the UI thread, where the buffers live.
    /// </summary>
    /// <exception cref="InvalidOperationException">Not called on a thread with a synchronization context.</exception>
    /// <remarks>Does nothing when already started, or once stopped.</remarks>
    public void Start()
    {
        if (IsRunning || IsStopped)
        {
            return;
        }

        _uiThread = SynchronizationContext.Current
            ?? throw new InvalidOperationException("The open files are followed from the UI thread, where the buffers live.");
        _timer = _time.CreateTimer(_ => OnTimer(), null, Interval, Interval);
        _logger.LogInformation("The open files are followed every {Interval} while the editor runs.", Interval);
    }

    /// <summary>
    /// Looks at every open text file once, and takes what changed. On the UI thread.
    /// </summary>
    /// <returns>
    /// A task that completes once every file has been looked at and dealt with; at once when stopped. A file still being
    /// looked at from before, or being saved, is left to the next time.
    /// </returns>
    public Task CheckNowAsync()
    {
        if (IsStopped)
        {
            return Task.CompletedTask;
        }

        foreach (DocumentViewModel closed in _unreadable.Keys.Except(_registry.Documents).ToList())
        {
            _unreadable.Remove(closed);
        }

        List<Task> checks = [];

        foreach (DocumentViewModel document in _registry.Documents.ToList())
        {
            if ((document is { IsHex: false, IsBeingWritten: false, FilePath: { } path }) && _checking.Add(document))
            {
                checks.Add(CheckAsync(document, path));
            }
        }

        return Task.WhenAll(checks);
    }

    /// <summary>
    /// Stops following the open files: no tick runs after this, and nothing already read is applied.
    /// </summary>
    public void Stop()
    {
        _stopping.Cancel();
        _timer?.Dispose();
        _timer = null;
    }

    /// <summary>
    /// Stops following the open files.
    /// </summary>
    public void Dispose() => Stop();

    private async Task CheckAsync(DocumentViewModel document, string path)
    {
        // Taken on this thread, with the buffer as it is now; its text is an immutable snapshot, read on the thread pool.
        FileStamp? known = document.DiskStamp;
        FileStamp? unreadable = _unreadable.TryGetValue(document, out FileStamp failed) ? failed : null;
        ITextSource? text = document.IsDirty ? null : document.Document.CreateSnapshot();

        // The buffer's own encoding, which may be one the user chose; detected only for a file never read.
        TextEncoding? encoding = known is null ? null : TextEncodings.For(document.FileFormat);

        try
        {
            // Always back through the dispatcher, even from a disk fast enough to have answered already: a buffer never
            // changes inside the call that asked, only between two turns of the UI thread.
            Finding finding = await Task
                .Run(() => LookAsync(path, known, unreadable, text, encoding, _stopping.Token), _stopping.Token)
                .ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.ForceYielding);

            if (IsStillAbout(document, path, known))
            {
                Apply(document, path, text, finding);
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped while the file was being read: the editor is closing.
        }
        finally
        {
            _checking.Remove(document);
        }
    }

    // Thread pool. The file as it is, against the buffer as it was; no text for a buffer with unsaved changes.
    private static async Task<Finding> LookAsync(
        string path,
        FileStamp? known,
        FileStamp? unreadable,
        ITextSource? text,
        TextEncoding? encoding,
        CancellationToken cancellationToken)
    {
        if (DocumentFile.Stamp(path) is not { } now)
        {
            return new Finding(FindingKind.Missing);
        }

        if (now == known)
        {
            return new Finding(FindingKind.Unchanged);
        }

        if (text is null)
        {
            // Text a session kept, or typed before the file was there: the file was never read, so nothing says it changed.
            return new Finding(known is null ? FindingKind.Unchanged : FindingKind.ChangedUnderEdits);
        }

        if (now == unreadable)
        {
            return new Finding(FindingKind.Unchanged);
        }

        try
        {
            DocumentContent content = await DocumentFile.ReadAsync(path, encoding, cancellationToken);

            return new Finding(FindingKind.Read) { Content = content, Change = TextSplice.Between(text.Text, content.Text) };
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return new Finding(FindingKind.Unreadable) { Stamp = now, Failure = failure };
        }
    }

    // Whether what was found is still about this buffer: open, under the same path, and not read or written since the
    // look began — a save's own write must not come back as another program's change.
    private bool IsStillAbout(DocumentViewModel document, string path, FileStamp? known)
        => !IsStopped
            && !document.IsBeingWritten
            && (document.DiskStamp == known)
            && _registry.Documents.Contains(document)
            && string.Equals(document.FilePath, path, FilePaths.Comparison);

    private void Apply(DocumentViewModel document, string path, ITextSource? text, Finding finding)
    {
        switch (finding.Kind)
        {
            case FindingKind.Unchanged:
                document.IsChangedOnDisk = false;
                break;

            case FindingKind.ChangedUnderEdits:
                MarkChanged(document);
                break;

            // Typed into while the file was being read.
            case FindingKind.Read when document.IsDirty:
                MarkChanged(document);
                break;

            // Compared with the text as it still is. If it moved — typed and undone meanwhile — the next look reads again.
            case FindingKind.Read when text?.Version.CompareAge(document.Document.Version) == 0:
                _unreadable.Remove(document);
                document.ApplyDiskChange(finding.Content!, finding.Change);
                break;

            case FindingKind.Unreadable:
                _unreadable[document] = finding.Stamp;
                _logger.LogWarning(finding.Failure, "{FilePath} changed on disk and could not be read again.", path);
                _status.Show($"{document.Title} changed on disk and could not be read again: {FileFailure.Describe(finding.Failure!)}");
                break;

            default:
                break;
        }
    }

    // Said once, when it becomes so: a log goes on changing twice a second under the same unsaved changes.
    private void MarkChanged(DocumentViewModel document)
    {
        if (document.IsChangedOnDisk)
        {
            return;
        }

        document.IsChangedOnDisk = true;
        _status.Show($"{document.Title} changed on disk. It is not reloaded while it has unsaved changes.");
    }

    // The timer's thread: the buffers belong to the UI thread, so the tick is posted there.
    private void OnTimer()
    {
        if ((_uiThread is not { } uiThread) || (Interlocked.Exchange(ref _tickPosted, 1) == 1))
        {
            return;
        }

        uiThread.Post(
            _ =>
            {
                Volatile.Write(ref _tickPosted, 0);
                CheckNowAsync().Forget();
            },
            null);
    }

    // The content and the change come with a file read; the stamp and the failure with one that could not be.
    private sealed record Finding(FindingKind Kind)
    {
        public DocumentContent? Content { get; init; }

        public TextSplice Change { get; init; }

        public FileStamp Stamp { get; init; }

        public Exception? Failure { get; init; }
    }
}
