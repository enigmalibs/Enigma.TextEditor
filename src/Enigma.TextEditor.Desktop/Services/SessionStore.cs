using System;
using System.IO;
using System.Threading;
using Enigma.TextEditor.Core.Sessions;
using Enigma.TextEditor.Core.Settings;
using Microsoft.Extensions.Logging;

namespace Enigma.TextEditor.Desktop.Services;

/// <summary>
/// Keeps the session in its file, for the instance that holds the session's lock.
/// </summary>
/// <remarks>
/// <para>
/// The lock is taken by the start's <see cref="TryClaim"/> and held for the life of the application:
/// disposing the store, as the container does when the application ends, lets the next instance take it.
/// </para>
/// <para>
/// Safe to use from any thread: the autosave writes from the thread pool while the window may write from its own.
/// The session is written every few seconds, so a folder that refuses it would fill the log: the first failure of a run
/// is logged as an error, the ones after it at Debug, and the next success says the session is written again.
/// </para>
/// <para>
/// A session that could not be read is never written over. It is read again a few times, since another program — a backup,
/// an antivirus, a sync client — may only hold it for a moment; then it is moved aside. When even that fails, nothing is
/// written for the rest of the run, and closing asks about unsaved changes.
/// </para>
/// </remarks>
public sealed class SessionStore : ISessionStore, IDisposable
{
    // How often a session that could not be read is read, in all.
    private const int ReadAttempts = 4;

    private readonly string _sessionFile;
    private readonly string _lockFile;
    private readonly ILogger<SessionStore> _logger;
    private readonly Lock _gate = new();

    // Written under the gate; read without it, so that asking who owns the session never waits for a write.
    private volatile SessionLock? _lock;
    private bool _claimed;
    private bool _failing;

    // Set by the load, before anything is saved: what is on the disk was neither read nor moved aside.
    private volatile bool _mustNotWrite;

    /// <summary>
    /// Initializes a new instance of the <see cref="SessionStore"/> class.
    /// </summary>
    /// <param name="sessionFile">The session file.</param>
    /// <param name="lockFile">The file the owner holds open.</param>
    /// <param name="logger">Where failures are logged.</param>
    public SessionStore(string sessionFile, string lockFile, ILogger<SessionStore> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionFile);
        ArgumentException.ThrowIfNullOrWhiteSpace(lockFile);

        _sessionFile = sessionFile;
        _lockFile = lockFile;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public bool IsOwner => _lock is not null;

    /// <inheritdoc />
    public string? LoadProblem { get; private set; }

    /// <summary>
    /// Gets how long to wait before reading again a session that could not be read.
    /// </summary>
    internal TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(250);

    /// <inheritdoc />
    public bool TryClaim()
    {
        lock (_gate)
        {
            if (!_claimed)
            {
                _claimed = true;
                _lock = SessionLock.TryAcquire(_lockFile);

                if (_lock is null)
                {
                    _logger.LogInformation("Another instance owns the session at {SessionFile}; this one neither restores nor saves it.", _sessionFile);
                }
            }

            return _lock is not null;
        }
    }

    /// <inheritdoc />
    public SessionState? Load()
    {
        if (!IsOwner)
        {
            return null;
        }

        SessionLoadResult result = SessionFile.Read(_sessionFile);

        for (int attempt = 1; result.CanRetry && (attempt < ReadAttempts); attempt++)
        {
            Thread.Sleep(RetryDelay);
            result = SessionFile.Read(_sessionFile);
        }

        result = SessionFile.SetAside(_sessionFile, result);
        _mustNotWrite = result.IsAtRisk;
        LoadProblem = Describe(result);

        if (result.IsAtRisk)
        {
            _logger.LogError(
                "What could not be read of the session at {SessionFile} could not be moved aside either. The session is not written until the editor starts again.",
                _sessionFile);
        }

        if (result.Failure is not null)
        {
            _logger.LogWarning(
                result.Failure,
                "The previous session could not be restored from {SessionFile}; starting without it. Moved aside to: {QuarantinedFile}.",
                _sessionFile,
                result.QuarantinedFilePath ?? "(not moved)");
        }

        if (result.MissingTexts.Count > 0)
        {
            _logger.LogWarning(
                "The previous session names unsaved text that could not be read, and those buffers come back without it: {MissingTexts}.",
                string.Join(", ", result.MissingTexts));
        }

        return result.State;
    }

    /// <summary>
    /// Writes a session that keeps no unsaved text of its own over the last one.
    /// </summary>
    /// <param name="state">The session.</param>
    /// <returns>Whether it was written.</returns>
    public bool Save(SessionState state) => Save(new SessionCapture(state, []));

    /// <inheritdoc />
    public bool Save(SessionCapture capture)
    {
        ArgumentNullException.ThrowIfNull(capture);

        if (!IsOwner || _mustNotWrite)
        {
            return false;
        }

        lock (_gate)
        {
            try
            {
                SessionFile.Write(_sessionFile, capture.State, capture.Texts);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException)
            {
                // ArgumentException too: the serializer refuses text it cannot write as UTF-8 — a lone surrogate — and
                // a window that is closing must not be stopped by that.
                if (_failing)
                {
                    _logger.LogDebug(failure, "The session still could not be written to {SessionFile}.", _sessionFile);
                }
                else
                {
                    _failing = true;
                    _logger.LogError(
                        failure,
                        "The session could not be written to {SessionFile}. Until it is written again, further failures are logged at Debug.",
                        _sessionFile);
                }

                return false;
            }

            if (_failing)
            {
                _failing = false;
                _logger.LogInformation("The session is written to {SessionFile} again.", _sessionFile);
            }

            return true;
        }
    }

    /// <summary>
    /// Lets go of the session, for the next instance to start to own.
    /// </summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _lock?.Dispose();
            _lock = null;
        }
    }

    // What the user has to know, on the status line's one line; the log has the rest.
    private static string? Describe(SessionLoadResult result)
    {
        if (result.IsAtRisk)
        {
            return "The previous session could not be read. It is left as it is, and this one is not kept: save your changes before you close.";
        }

        if (result.Failure is not null)
        {
            return $"The previous session could not be read. It was set aside as {AppPaths.QuarantinedSessionFileName}.";
        }

        return result.UnreadTexts.Count > 0
            ? $"Some unsaved text of the previous session could not be read. It was set aside in {AppPaths.QuarantinedUnsavedFolderName}."
            : null;
    }
}
