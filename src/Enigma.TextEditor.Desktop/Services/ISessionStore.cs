using Enigma.TextEditor.Core.Sessions;

namespace Enigma.TextEditor.Desktop.Services;

/// <summary>
/// Where the editor keeps what it showed when it closed, for the next start to bring back.
/// </summary>
/// <remarks>
/// Only the instance that owns the session restores and saves it (see <see cref="SessionLock"/>); for any other,
/// <see cref="Load"/> has nothing and <see cref="Save"/> writes nothing, and that instance works as if there were no
/// session at all. Every failure is logged here and comes back as a plain answer.
/// </remarks>
public interface ISessionStore
{
    /// <summary>
    /// Gets a value indicating whether this instance owns the session: whether <see cref="TryClaim"/> got it.
    /// </summary>
    bool IsOwner { get; }

    /// <summary>
    /// Gets what the user should be told about the last <see cref="Load"/>, in one line: that something of the previous
    /// session could not be read, and where it is now. <see langword="null"/> when nothing was lost.
    /// </summary>
    string? LoadProblem { get; }

    /// <summary>
    /// Claims the session for this instance, until the application ends. Called once, by the start, before
    /// <see cref="Load"/>; what another instance owned then is not asked for again.
    /// </summary>
    /// <returns>Whether this instance owns it; not when another one does.</returns>
    bool TryClaim();

    /// <summary>
    /// Reads the session the editor last closed with. Off the UI thread: it reads the disk, and waits for a file another
    /// program holds.
    /// </summary>
    /// <returns>
    /// The session; or <see langword="null"/> when there is none, when it could not be used — moved aside and
    /// logged — or when this instance does not own it.
    /// </returns>
    SessionState? Load();

    /// <summary>
    /// Writes a session over the last one, with the unsaved texts it names that are not on the disk yet.
    /// </summary>
    /// <param name="capture">The session, and its texts.</param>
    /// <returns>Whether it was written; <see langword="false"/> when it failed — logged — when the last one could
    /// be neither read nor moved aside, or when this instance does not own it.</returns>
    bool Save(SessionCapture capture);
}
