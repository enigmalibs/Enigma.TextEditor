using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Enigma.TextEditor.Core.Layout;
using Enigma.TextEditor.Core.Settings;

namespace Enigma.TextEditor.Core.Sessions;

/// <summary>
/// Reads and writes the session file: what the editor showed when it closed, unsaved text included.
/// </summary>
/// <remarks>
/// <para>
/// The file can hold the only copy of text the user never saved, so it is written beside itself and moved over the
/// old one: a write that fails half-way — a full disk, a killed process — leaves the previous session whole rather
/// than half of a new one.
/// </para>
/// <para>
/// Each buffer's unsaved text is a file of its own, in the <see cref="AppPaths.UnsavedFolderName"/> folder beside the
/// session (format version 2): written before the session that names it, each the same way, and the files the new
/// session no longer names deleted only after it — so whichever session the disk holds, the texts it names are there
/// and whole. A text whose name is already on the disk is not written again: a name stands for one text.
/// </para>
/// <para>
/// For the same reason a file that cannot be used is moved aside to
/// <see cref="AppPaths.QuarantinedSessionFileName"/> rather than deleted or left for the next close to overwrite:
/// whatever text it holds can still be dug out by hand — and its unsaved-text folder with it, to
/// <see cref="AppPaths.QuarantinedUnsavedFolderName"/>. The settings file is recovered the same way.
/// </para>
/// <para>
/// What could not be read is not the same as what is not there: another program can hold a file for a moment. It is
/// said apart (<see cref="SessionLoadResult.CanRetry"/>), so that the caller tries again before it has the file moved
/// aside (<see cref="SetAside"/>), and so that nothing is written over what is still where it was
/// (<see cref="SessionLoadResult.IsAtRisk"/>).
/// </para>
/// </remarks>
public static class SessionFile
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    // UTF-8 without a mark, refusing what it cannot encode — a lone surrogate — rather than writing a '?' in its place:
    // the write then fails, as the session's own JSON does, and closing asks about the changes instead.
    private static readonly UTF8Encoding TextEncoding = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    // What an unsaved-text file may be called: a plain name, so that a session can never point outside its folder.
    private static readonly Regex TextFileName = new(@"^[A-Za-z0-9_-]{1,96}\.txt$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    /// <summary>
    /// The folder that holds the unsaved texts of a session file.
    /// </summary>
    /// <param name="path">The session file.</param>
    /// <returns>The folder beside it.</returns>
    public static string UnsavedFolderFor(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, AppPaths.UnsavedFolderName);
    }

    /// <summary>
    /// Whether a name may be an unsaved-text file's: letters, digits, <c>-</c> and <c>_</c>, then <c>.txt</c>.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether it is one.</returns>
    public static bool IsTextFileName(string? name) => (name is not null) && TextFileName.IsMatch(name);

    /// <summary>
    /// Writes a session, replacing whichever was there, with no unsaved text of its own to write.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="state">The session.</param>
    /// <exception cref="IOException">The file could not be written; the previous one is left as it was.</exception>
    /// <exception cref="UnauthorizedAccessException">The file or its folder is not writable.</exception>
    public static void Write(string path, SessionState state) => Write(path, state, []);

    /// <summary>
    /// Writes a session, replacing whichever was there: the unsaved texts first, then the session that names them, then
    /// away with the texts no longer named.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="state">The session.</param>
    /// <param name="texts">The unsaved texts its buffers name; one already on the disk is not written again.</param>
    /// <exception cref="IOException">The file could not be written; the previous one is left as it was.</exception>
    /// <exception cref="UnauthorizedAccessException">The file or its folder is not writable.</exception>
    /// <exception cref="ArgumentException">A text's name is not one <see cref="IsTextFileName"/> accepts, or it cannot be encoded.</exception>
    public static void Write(string path, SessionState state, IReadOnlyList<SessionText> texts)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(texts);

        if (Path.GetDirectoryName(path) is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
        }

        string unsaved = UnsavedFolderFor(path);

        foreach (SessionText text in texts)
        {
            WriteText(unsaved, text);
        }

        WriteAtomically(path, stream => JsonSerializer.Serialize(stream, state, Json));

        // Only now: the session on the disk until a moment ago may have named them.
        DeleteTextsNotNamed(unsaved, state);
    }

    /// <summary>
    /// Reads a session, checking everything a restore will rely on.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>
    /// The session; or none, without a failure, when there is no file; or none with the failure when the file could
    /// not be read or does not hold a session this editor can restore — moved aside in the second case. A file that
    /// could not be read stays where it is: read it again, then have it set aside with <see cref="SetAside"/>.
    /// </returns>
    public static SessionLoadResult Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string json;

        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception failure) when (failure is FileNotFoundException or DirectoryNotFoundException)
        {
            // Asked by reading rather than with File.Exists, which also says no to a file it may not look at.
            return SessionLoadResult.None;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // Not the content's fault, and possibly passing: the file stays where it is.
            return SessionLoadResult.Unread(failure);
        }

        SessionState state;

        try
        {
            state = JsonSerializer.Deserialize<SessionState>(json, Json)
                ?? throw new InvalidDataException("The session file is empty.");
            Validate(state);
        }
        catch (Exception failure) when (failure is JsonException or InvalidDataException or NotSupportedException)
        {
            return Quarantine(path, failure);
        }

        return ReadTexts(path, state);
    }

    /// <summary>
    /// Moves aside what a read could not read, so that the next write does not replace it: the session file with every
    /// text, or the texts a session that was read had to come back without.
    /// </summary>
    /// <param name="path">The session file.</param>
    /// <param name="result">What <see cref="Read"/> came back with.</param>
    /// <returns>
    /// The same outcome, saying where things went; <see cref="SessionLoadResult.IsAtRisk"/> when something could not be
    /// moved either.
    /// </returns>
    public static SessionLoadResult SetAside(string path, SessionLoadResult result)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(result);

        if (!result.IsAtRisk)
        {
            return result;
        }

        return result.State is { } state
            ? SessionLoadResult.Loaded(state, result.MissingTexts, result.UnreadTexts, isAtRisk: !TrySetTextsAside(path, result.UnreadTexts))
            : Quarantine(path, result.Failure!);
    }

    // The texts the buffers name, read into each buffer; a file that has gone leaves its buffer without, and is named. One
    // that is there and could not be read is named apart: its text may be the only copy.
    private static SessionLoadResult ReadTexts(string path, SessionState state)
    {
        if (!state.Documents.Any(document => document.UnsavedTextFile is not null))
        {
            return SessionLoadResult.Loaded(state);
        }

        string unsaved = UnsavedFolderFor(path);
        List<string> missing = [];
        List<string> unread = [];
        bool canRetry = false;
        List<SessionDocument> documents = [];

        foreach (SessionDocument document in state.Documents)
        {
            if (document.UnsavedTextFile is not { } name)
            {
                documents.Add(document);

                continue;
            }

            try
            {
                documents.Add(document with { UnsavedText = File.ReadAllText(Path.Combine(unsaved, name), TextEncoding), UnsavedTextFile = null });
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or DecoderFallbackException)
            {
                missing.Add(name);
                documents.Add(document with { UnsavedTextFile = null });

                if (failure is not (FileNotFoundException or DirectoryNotFoundException))
                {
                    unread.Add(name);
                    canRetry |= failure is not DecoderFallbackException;
                }
            }
        }

        return SessionLoadResult.Loaded(state with { Documents = documents }, missing, unread, isAtRisk: unread.Count > 0, canRetry);
    }

    // Beside its final name, flushed to the disk, then moved over it.
    private static void WriteText(string folder, SessionText text)
    {
        if (!IsTextFileName(text.FileName))
        {
            throw new ArgumentException($"'{text.FileName}' is not a name an unsaved text may have.", nameof(text));
        }

        string target = Path.Combine(folder, text.FileName);

        if (File.Exists(target))
        {
            return;
        }

        Directory.CreateDirectory(folder);
        WriteAtomically(
            target,
            stream =>
            {
                using StreamWriter writer = new(stream, TextEncoding, bufferSize: 64 * 1024, leaveOpen: true);
                text.WriteTo(writer);
            });
    }

    private static void WriteAtomically(string path, Action<Stream> write)
    {
        // The process in the name: two instances may write at once, and must not write into each other's file.
        string temporary = $"{path}.{Environment.ProcessId}.tmp";
        bool moved = false;

        try
        {
            using (FileStream stream = new(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                write(stream);

                // On the disk before the move, or a power cut just after it could leave the new name on an empty file.
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, path, overwrite: true);
            moved = true;
        }
        finally
        {
            if (!moved)
            {
                TryDelete(temporary);
            }
        }
    }

    // The files of the folder the session no longer names, and any temporary one a killed write left: only the instance
    // that owns the session writes here.
    private static void DeleteTextsNotNamed(string folder, SessionState state)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        HashSet<string> named = new(
            state.Documents.Select(document => document.UnsavedTextFile).OfType<string>(),
            StringComparer.OrdinalIgnoreCase);

        try
        {
            foreach (string file in Directory.EnumerateFiles(folder))
            {
                if (!named.Contains(Path.GetFileName(file)))
                {
                    TryDelete(file);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Left for the next write: a stray file is harmless, the session written names what it needs.
        }
    }

    /// <summary>
    /// Checks a session against everything a restore will index into, so that the restore never has to.
    /// </summary>
    /// <exception cref="InvalidDataException">Something does not hold.</exception>
    private static void Validate(SessionState state)
    {
        if ((state.Version < SessionState.OldestVersion) || (state.Version > SessionState.CurrentVersion))
        {
            throw new InvalidDataException(
                $"The session file is version {state.Version}; this editor reads versions {SessionState.OldestVersion} to {SessionState.CurrentVersion}.");
        }

        // A file can say null for anything, whatever the types claim.
        if ((state.Layout is null) || (state.Panes is null) || (state.Documents is null))
        {
            throw new InvalidDataException("The session file has no layout, panes or documents.");
        }

        HashSet<int> leaves = [.. Leaves(state.Layout)];
        HashSet<int> panes = [];

        foreach (SessionPane pane in state.Panes)
        {
            if ((pane?.Tabs is null) || !panes.Add(pane.Id))
            {
                throw new InvalidDataException("A pane of the session is missing its tabs or appears twice.");
            }

            // A pane with tabs shows one of them; an empty pane shows none.
            bool showsATab = pane.Tabs.Count == 0
                ? pane.ActiveTab == -1
                : (pane.ActiveTab >= 0) && (pane.ActiveTab < pane.Tabs.Count);

            if (!showsATab)
            {
                throw new InvalidDataException($"The pane {pane.Id} shows a tab it does not have.");
            }

            foreach (SessionTab tab in pane.Tabs)
            {
                ValidateTab(tab, state.Documents.Count);
            }
        }

        if (!panes.SetEquals(leaves))
        {
            throw new InvalidDataException("The session's panes are not the panes of its layout.");
        }

        if (!panes.Contains(state.ActivePane))
        {
            throw new InvalidDataException($"The active pane {state.ActivePane} is not in the session's layout.");
        }

        foreach (SessionDocument document in state.Documents)
        {
            ValidateDocument(document);
        }
    }

    private static IEnumerable<int> Leaves(LayoutSnapshot snapshot)
    {
        // Built for the checks it makes — every node a pane or a whole split, no id twice — and thrown away.
        try
        {
            _ = LayoutTree.FromSnapshot(snapshot);
        }
        catch (ArgumentException failure)
        {
            throw new InvalidDataException($"The session's layout is not a layout: {failure.Message}", failure);
        }

        List<int> ids = [];
        Collect(snapshot, ids);

        return ids;

        static void Collect(LayoutSnapshot node, List<int> ids)
        {
            if (node.Pane is { } id)
            {
                // Below the top: the tree numbers the next pane it creates one past the highest it holds.
                if ((id < 0) || (id == int.MaxValue))
                {
                    throw new InvalidDataException($"The pane id {id} is out of range.");
                }

                ids.Add(id);

                return;
            }

            if ((node.Axis is not { } axis) || !Enum.IsDefined(axis) || !double.IsFinite(node.Ratio ?? 0.5))
            {
                throw new InvalidDataException("A split of the session's layout has no valid axis or ratio.");
            }

            Collect(node.First!, ids);
            Collect(node.Second!, ids);
        }
    }

    private static void ValidateTab(SessionTab tab, int documents)
    {
        if (tab is null)
        {
            throw new InvalidDataException("A tab of the session is empty.");
        }

        if ((tab.Document < 0) || (tab.Document >= documents))
        {
            throw new InvalidDataException($"A tab shows the document {tab.Document}, which the session does not have.");
        }

        if ((tab.CaretOffset < 0) || (tab.HexRow < -1) || (tab.TopLine < 0)
            || !IsOffset(tab.VerticalScrollOffset) || !IsOffset(tab.HorizontalScrollOffset) || !IsOffset(tab.TopLineOffset))
        {
            throw new InvalidDataException("A tab of the session has a caret or a scroll position out of range.");
        }

        static bool IsOffset(double value) => double.IsFinite(value) && (value >= 0);
    }

    private static void ValidateDocument(SessionDocument document)
    {
        if ((document is null) || string.IsNullOrWhiteSpace(document.UntitledName))
        {
            throw new InvalidDataException("A document of the session has no name.");
        }

        if ((document.FilePath is { } path) && !Path.IsPathFullyQualified(path))
        {
            throw new InvalidDataException($"The document path '{path}' is not a full path.");
        }

        if (document.IsHex && ((document.FilePath is null) || (document.UnsavedText is not null) || (document.UnsavedTextFile is not null)))
        {
            throw new InvalidDataException("A hex document of the session has no file, or text of its own.");
        }

        if (document.UnsavedTextFile is { } name)
        {
            // Never a path: a session must not reach a file outside its own folder.
            if (!IsTextFileName(name) || (document.UnsavedText is not null))
            {
                throw new InvalidDataException($"A document of the session names '{name}' for its text, which is not a text file of the session.");
            }
        }

        if ((document.CodePage <= 0) || (document.IndentSize < 1) || !Enum.IsDefined(document.LineEndings))
        {
            throw new InvalidDataException("A document of the session has an encoding, indentation or line ending out of range.");
        }
    }

    // The session file and its texts, moved aside together: the next write would otherwise delete every text the file
    // names. Whatever could not be moved is still where that write would replace it.
    private static SessionLoadResult Quarantine(string path, Exception failure)
    {
        bool texts = TrySetTextsAside(path, null);
        string quarantined = Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, AppPaths.QuarantinedSessionFileName);

        try
        {
            File.Move(path, quarantined, overwrite: true);

            return SessionLoadResult.Failed(failure, quarantined, isAtRisk: !texts);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return SessionLoadResult.Failed(failure, null, isAtRisk: true);
        }
    }

    // One by one, beside what an earlier session left there: a set-aside folder is only ever added to, because nothing
    // tells whether its texts were looked at since. All of the folder's when no names are given.
    private static bool TrySetTextsAside(string path, IReadOnlyCollection<string>? names)
    {
        string unsaved = UnsavedFolderFor(path);
        string quarantined = Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, AppPaths.QuarantinedUnsavedFolderName);

        if (!Directory.Exists(unsaved))
        {
            return true;
        }

        bool all = true;

        try
        {
            Directory.CreateDirectory(quarantined);

            foreach (string file in names?.Select(name => Path.Combine(unsaved, name)) ?? [.. Directory.EnumerateFiles(unsaved)])
            {
                all &= TryMove(file, Path.Combine(quarantined, Path.GetFileName(file)));
            }

            if (all && (names is null))
            {
                Directory.Delete(unsaved);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The folder itself refused. An empty one left behind is harmless; a text in it is still at risk.
            return all && !HasFiles(unsaved);
        }

        return all;
    }

    private static bool TryMove(string source, string destination)
    {
        try
        {
            File.Move(source, destination, overwrite: true);

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Still where it was. The caller is told, and writes nothing over it.
            return false;
        }
    }

    // Yes when it cannot be told: the answer decides whether something may be written over.
    private static bool HasFiles(string folder)
    {
        try
        {
            return Directory.EnumerateFiles(folder).Any();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A stray temporary file is harmless; the next write replaces it.
        }
    }
}
