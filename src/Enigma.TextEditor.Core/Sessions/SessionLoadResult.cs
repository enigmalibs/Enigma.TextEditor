using System;
using System.Collections.Generic;

namespace Enigma.TextEditor.Core.Sessions;

/// <summary>
/// What <see cref="SessionFile.Read(string)"/> came back with: the session, or nothing — and, when there
/// was a file but it could not be used, why and where it went.
/// </summary>
public sealed class SessionLoadResult
{
    private SessionLoadResult(SessionState? state, Exception? failure, string? quarantinedFilePath)
    {
        State = state;
        Failure = failure;
        QuarantinedFilePath = quarantinedFilePath;
    }

    /// <summary>
    /// Gets the session, or <see langword="null"/> when there is none to restore.
    /// </summary>
    public SessionState? State { get; }

    /// <summary>
    /// Gets why the file could not be used, or <see langword="null"/> when it was read or was not there.
    /// </summary>
    public Exception? Failure { get; }

    /// <summary>
    /// Gets where an unusable file was moved to, or <see langword="null"/> when nothing was moved.
    /// </summary>
    public string? QuarantinedFilePath { get; }

    internal static SessionLoadResult None { get; } = new(null, null, null);

    /// <summary>
    /// Gets the unsaved-text files the session names but that could not be read: those buffers come back without their
    /// text — a file read again from the disk, an untitled buffer empty. The session itself is still used.
    /// </summary>
    public IReadOnlyList<string> MissingTexts { get; private init; } = [];

    /// <summary>
    /// Gets the texts among <see cref="MissingTexts"/> that are there and could not be read: another program holds them,
    /// they may not be opened, or they are not text. Each may be the only copy of what the user typed.
    /// </summary>
    public IReadOnlyList<string> UnreadTexts { get; private init; } = [];

    /// <summary>
    /// Gets a value indicating whether something that was not read is still where the next
    /// <see cref="SessionFile.Write(string, SessionState)"/> would replace or delete it. Nothing may be written until
    /// <see cref="SessionFile.SetAside"/> has moved it.
    /// </summary>
    public bool IsAtRisk { get; private init; }

    /// <summary>
    /// Gets a value indicating whether reading again may succeed: the file system refused, not the content.
    /// </summary>
    public bool CanRetry { get; private init; }

    internal static SessionLoadResult Loaded(
        SessionState state,
        IReadOnlyList<string>? missingTexts = null,
        IReadOnlyList<string>? unreadTexts = null,
        bool isAtRisk = false,
        bool canRetry = false)
        => new(state, null, null)
        {
            MissingTexts = missingTexts ?? [],
            UnreadTexts = unreadTexts ?? [],
            IsAtRisk = isAtRisk,
            CanRetry = canRetry,
        };

    // The session file itself, which stays where it is.
    internal static SessionLoadResult Unread(Exception failure) => new(null, failure, null) { IsAtRisk = true, CanRetry = true };

    internal static SessionLoadResult Failed(Exception failure, string? quarantinedFilePath, bool isAtRisk)
        => new(null, failure, quarantinedFilePath) { IsAtRisk = isAtRisk };
}
