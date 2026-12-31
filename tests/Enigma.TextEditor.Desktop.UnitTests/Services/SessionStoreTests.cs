using System;
using System.IO;
using System.Linq;
using System.Threading;
using Enigma.TextEditor.Core.Layout;
using Enigma.TextEditor.Core.Sessions;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Services;

/// <summary>
/// The store the session is written through: written every few seconds, so a folder that refuses it must not fill the
/// log.
/// </summary>
public sealed class SessionStoreTests
{
    [Fact]
    public void AskingWhoOwnsTheSession_ClaimsNothing()
    {
        using TempFolder folder = new();
        string lockFile = Path.Combine(folder.PathOf("not there yet"), AppPaths.SessionLockFileName);
        using SessionStore store = new(folder.PathOf(AppPaths.SessionFileName), lockFile, new RecordingLogger<SessionStore>());

        Assert.False(store.IsOwner);
        Assert.Null(store.Load());
        Assert.False(store.Save(Empty()));
        Assert.Empty(Directory.EnumerateFileSystemEntries(folder.Root));

        Assert.True(store.TryClaim());
        Assert.True(store.IsOwner);
        Assert.True(store.Save(Empty()));
    }

    [Fact]
    public void OneInstanceOwnsTheSession_AndTheOtherIsToldOnce()
    {
        using TempFolder folder = new();
        RecordingLogger<SessionStore> logger = new();
        SessionStore first = NewStore(folder, new RecordingLogger<SessionStore>(), TimeSpan.Zero);
        using SessionStore second = NewStore(folder, logger, TimeSpan.Zero);

        Assert.True(first.TryClaim());
        Assert.True(first.TryClaim());
        Assert.False(second.TryClaim());

        // Let go meanwhile, and still not taken: the second one restored nothing it could write over.
        first.Dispose();
        Assert.False(first.IsOwner);
        Assert.False(second.TryClaim());
        Assert.False(second.IsOwner);
        Assert.Single(logger.Entries);
    }

    [Fact]
    public void ARunOfFailedWrites_IsLoggedOnceAsAnError_AndTheNextWriteSaysItIsWrittenAgain()
    {
        using TempFolder folder = new();
        RecordingLogger<SessionStore> logger = new();
        using SessionStore store = new(folder.PathOf(AppPaths.SessionFileName), folder.PathOf(AppPaths.SessionLockFileName), logger);
        Assert.True(store.TryClaim());

        // A folder where the file should be: the session can be neither written nor moved over it.
        Directory.CreateDirectory(folder.PathOf(AppPaths.SessionFileName));

        Assert.False(store.Save(Empty()));
        Assert.False(store.Save(Empty()));
        Assert.False(store.Save(Empty()));

        Directory.Delete(folder.PathOf(AppPaths.SessionFileName));
        Assert.True(store.Save(Empty()));
        Assert.True(store.Save(Empty()));

        Assert.Equal(
            [LogLevel.Error, LogLevel.Debug, LogLevel.Debug, LogLevel.Information],
            logger.Entries.Select(entry => entry.Level));
    }

    [Fact]
    public void ASessionHeldForAMoment_IsReadOnceItIsLetGo()
    {
        using TempFolder folder = new();
        SessionFile.Write(folder.PathOf(AppPaths.SessionFileName), Empty());
        using SessionStore store = NewStore(folder, new RecordingLogger<SessionStore>(), TimeSpan.FromMilliseconds(100));
        FileStream held = new(folder.PathOf(AppPaths.SessionFileName), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        using Timer release = new(_ => held.Dispose(), null, TimeSpan.FromMilliseconds(50), Timeout.InfiniteTimeSpan);

        Assert.True(store.TryClaim());
        Assert.NotNull(store.Load());

        Assert.Null(store.LoadProblem);
        Assert.False(File.Exists(folder.PathOf(AppPaths.QuarantinedSessionFileName)));
        Assert.True(store.Save(Empty()));
    }

    [Fact]
    public void ASessionThatCannotBeRead_IsSetAside_AndSaidSo_AndTheNextOneIsKept()
    {
        using TempFolder folder = new();
        WriteWithText(folder, "precious");
        using SessionStore store = NewStore(folder, new RecordingLogger<SessionStore>(), TimeSpan.Zero);
        Assert.True(store.TryClaim());

        // Held against reading, but not against being moved: Windows has a flag for that, and elsewhere a move never asks.
        FileShare share = OperatingSystem.IsWindows() ? FileShare.Delete : FileShare.None;

        using (FileStream held = new(folder.PathOf(AppPaths.SessionFileName), FileMode.Open, FileAccess.ReadWrite, share))
        {
            Assert.Null(store.Load());
        }

        Assert.Contains(AppPaths.QuarantinedSessionFileName, store.LoadProblem, StringComparison.Ordinal);
        Assert.True(store.Save(Empty()));
        Assert.Equal("precious", File.ReadAllText(Path.Combine(folder.PathOf(AppPaths.QuarantinedUnsavedFolderName), "a-1.txt")));
    }

    [Fact]
    public void ASessionThatCanBeNeitherReadNorSetAside_IsNeverWrittenOver()
    {
        using TempFolder folder = new();
        RecordingLogger<SessionStore> logger = new();
        WriteWithText(folder, "precious");
        File.WriteAllText(folder.PathOf(AppPaths.SessionFileName), "{ not a session");
        Directory.CreateDirectory(Path.Combine(folder.PathOf(AppPaths.QuarantinedSessionFileName), "in the way"));
        using SessionStore store = NewStore(folder, logger, TimeSpan.Zero);

        Assert.True(store.TryClaim());
        Assert.Null(store.Load());

        Assert.False(store.Save(Empty()));
        Assert.False(store.Save(Empty()));
        Assert.Equal("{ not a session", File.ReadAllText(folder.PathOf(AppPaths.SessionFileName)));
        Assert.Contains("save your changes", store.LoadProblem, StringComparison.Ordinal);
        Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Error);
    }

    private static SessionStore NewStore(TempFolder folder, ILogger<SessionStore> logger, TimeSpan retryDelay)
        => new(folder.PathOf(AppPaths.SessionFileName), folder.PathOf(AppPaths.SessionLockFileName), logger) { RetryDelay = retryDelay };

    private static void WriteWithText(TempFolder folder, string text)
        => SessionFile.Write(
            folder.PathOf(AppPaths.SessionFileName),
            Empty() with { Documents = [new SessionDocument(null, "Untitled-1", UnsavedTextFile: "a-1.txt")] },
            [new SessionText("a-1.txt", writer => writer.Write(text))]);

    private static SessionState Empty()
        => new(SessionState.CurrentVersion, new LayoutSnapshot(Pane: 0), 0, [new SessionPane(0, [], -1)], []);
}
