using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Configuration;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Enigma.TextEditor.Desktop.UnitTests.Infrastructure;

/// <summary>
/// The editor's view-models and services wired over fakes for the user's side — pickers and messages —
/// and real file I/O in a temporary folder.
/// </summary>
/// <remarks>
/// Build it on the thread the test works on: a buffer belongs to the thread that created it.
/// </remarks>
internal sealed class EditorHarness : IDisposable
{
    /// <param name="configure">Changes the settings before anything reads them.</param>
    /// <param name="firstRun">Whether the window's start is a first one.</param>
    /// <param name="sessionFolder">
    /// Where the session is kept: this harness's own folder when omitted, another harness's to start from what it
    /// closed with.
    /// </param>
    public EditorHarness(Action<AppSettings>? configure = null, FirstRunState? firstRun = null, string? sessionFolder = null)
    {
        Settings = SettingsLoader.Load(Folder.PathOf(AppPaths.SettingsFileName)).Config;
        configure?.Invoke(Settings.Value);

        Registry = new DocumentRegistry();
        Documents = new DocumentService(Registry, Prompts, Messages, Settings, Languages, Binary, Confirm, NullLogger<DocumentService>.Instance);
        Preferences = new EditorPreferences(Settings);
        Shell = new ShellViewModel(new ShellPreferences(Settings));
        Vim = new VimSession(Settings, StatusLine);
        ExCommands = new ExCommandHandler(Shutdown, StatusLine, Help, Languages, LanguagePicker);
        WindowCommands = new WindowCommandHandler(ExCommands, StatusLine);
        Intake = new FileIntake(Documents, Registry, Prompts, StatusLine);
        SidePanel = new SidePanelViewModel(new MarkdownPreviewViewModel(Preferences, Links, StatusLine, Clock), new HexPanelViewModel(Preferences, Clock));
        Workspace = new WorkspaceViewModel(Documents, Registry, Intake, Unsaved, StatusLine, Vim, VimShared, Preferences, ExCommands, WindowCommands, Clipboard, SidePanel);
        Explorer = new FileExplorerViewModel(Workspace, Prompts, ExplorerPrompts, Messages, Trash, ExplorerLog);
        StatusBar = new StatusBarViewModel(Workspace, StatusLine);
        Tools = new ToolsViewModel(Workspace, LanguagePicker, EncodingPicker, Confirm, Documents);
        SettingsWriter = new SettingsWriter(Settings, Messages, NullLogger<SettingsWriter>.Instance);
        SettingsMenu = new SettingsMenuViewModel(Settings, SettingsWriter, Theme, Vim, Preferences, Shell.Preferences);
        PreferencesPage = new PreferencesViewModel(Settings, SettingsMenu);
        Session = new SessionStore(
            Path.Combine(sessionFolder ?? Folder.Root, AppPaths.SessionFileName),
            Path.Combine(sessionFolder ?? Folder.Root, AppPaths.SessionLockFileName),
            NullLogger<SessionStore>.Instance);

        // Written on the spot rather than on the thread pool: a tick is over once the dispatcher has run it.
        Autosave = new SessionAutosave(Session, Clock, NullLogger<SessionAutosave>.Instance, work => Task.FromResult(work()));
        WorkspaceSession = new WorkspaceSession(Documents, Registry, StatusLine);
        DiskChanges = new DiskChangeWatcher(Registry, StatusLine, Clock, DiskChangesLog);
        Lifecycle = new EditorLifecycle(Workspace, WorkspaceSession, Explorer, firstRun ?? FirstRunState.Returning, FirstRunDialog, Session, Autosave, DiskChanges, Shutdown);
        Window = new MainWindowViewModel(Workspace, Explorer, StatusBar, Tools, SettingsMenu, Shell, PreferencesPage, About, Help, Shutdown, Lifecycle);
    }

    /// <summary>
    /// Gets the clock the autosave and the disk watcher tick on: it moves only when a test moves it.
    /// </summary>
    public ManualTimeProvider Clock { get; } = new();

    /// <summary>
    /// Gets what turns the editor area into a session and back.
    /// </summary>
    public WorkspaceSession WorkspaceSession { get; }

    /// <summary>
    /// Gets the window's start and close: first run, session, autosave.
    /// </summary>
    public EditorLifecycle Lifecycle { get; }

    /// <summary>
    /// Gets what keeps the session while the editor runs.
    /// </summary>
    public SessionAutosave Autosave { get; }

    /// <summary>
    /// Gets what follows the open files on the disk.
    /// </summary>
    public DiskChangeWatcher DiskChanges { get; }

    /// <summary>
    /// Gets what the disk watcher logged.
    /// </summary>
    public RecordingLogger<DiskChangeWatcher> DiskChangesLog { get; } = new();

    /// <summary>
    /// Gets where the session is kept — in the temporary folder, never the user's own.
    /// </summary>
    public SessionStore Session { get; }

    public TempFolder Folder { get; } = new();

    public IConfig<AppSettings> Settings { get; }

    public FakeFilePrompts Prompts { get; } = new();

    public FakeFileExplorerPrompts ExplorerPrompts { get; } = new();

    public FakeTrashService Trash { get; } = new();

    /// <summary>
    /// Gets the clipboard the paths are copied to: a recording, never the developer's own.
    /// </summary>
    public FakeClipboardService Clipboard { get; } = new();

    /// <summary>
    /// Gets what the links of the preview open: a recording, never the developer's own browser.
    /// </summary>
    public FakeLinkLauncher Links { get; } = new();

    /// <summary>
    /// Gets what the explorer logged.
    /// </summary>
    public RecordingLogger<FileExplorerViewModel> ExplorerLog { get; } = new();

    public FakeMessageService Messages { get; } = new();

    public FakeAppShutdown Shutdown { get; } = new();

    public FakeUnsavedChangesPrompt Unsaved { get; } = new();

    public FakeBinaryFilePrompt Binary { get; } = new();

    public FakeThemeService Theme { get; } = new();

    public FakeAboutDialogService About { get; } = new();

    public FakeHelpDialogService Help { get; } = new();

    public ShellViewModel Shell { get; }

    public FakeFirstRunDialogService FirstRunDialog { get; } = new();

    public SettingsWriter SettingsWriter { get; }

    public SettingsMenuViewModel SettingsMenu { get; }

    public PreferencesViewModel PreferencesPage { get; }

    public StatusMessages StatusLine { get; } = new();

    public VimSession Vim { get; }

    public Enigma.TextEditor.Core.Vim.VimSharedState VimShared { get; } = new();

    /// <summary>
    /// Gets the language catalog, shared by every harness: building it parses the grammar index.
    /// </summary>
    public LanguageCatalog Languages => SharedLanguages.Value;

    public FakeLanguagePicker LanguagePicker { get; } = new();

    public FakeEncodingPicker EncodingPicker { get; } = new();

    public FakeConfirmationPrompt Confirm { get; } = new();

    public ToolsViewModel Tools { get; }

    private static readonly Lazy<LanguageCatalog> SharedLanguages = new(() => new LanguageCatalog());

    public DocumentRegistry Registry { get; }

    public DocumentService Documents { get; }

    public EditorPreferences Preferences { get; }

    public WorkspaceViewModel Workspace { get; }

    /// <summary>
    /// Gets the panel on the right of the panes, closed until a test opens it. It follows a change once
    /// <see cref="Clock"/> has moved.
    /// </summary>
    public SidePanelViewModel SidePanel { get; }

    public ExCommandHandler ExCommands { get; }

    public FileIntake Intake { get; }

    public WindowCommandHandler WindowCommands { get; }

    public FileExplorerViewModel Explorer { get; }

    public StatusBarViewModel StatusBar { get; }

    public MainWindowViewModel Window { get; }

    public void Dispose()
    {
        DiskChanges.Dispose();
        Explorer.Dispose();
        SettingsWriter.Dispose();

        // The lock before the folder it sits in, which cannot be removed while it is held.
        Autosave.Dispose();
        Session.Dispose();
        Folder.Dispose();
    }
}
