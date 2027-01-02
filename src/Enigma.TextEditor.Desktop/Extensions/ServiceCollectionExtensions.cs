using System;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Logging.NLog;
using Enigma.TextEditor.Core;
using Enigma.TextEditor.Core.Configuration;
using Enigma.TextEditor.Core.Files;
using Enigma.TextEditor.Core.Instances;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Core.Vim;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using NLog.Targets;

namespace Enigma.TextEditor.Desktop.Extensions;

/// <summary>
/// The application's service registrations, grouped the way the composition root adds them.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// How many days of log files are kept.
    /// </summary>
    public const int LogRetentionDays = 14;

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the six Enigma.Avalonia.Desktop services. The library ships no registration of its
        /// own; three of them need a host control and two a storage provider, handed over by the
        /// composition root before the window is shown.
        /// </summary>
        public void AddEnigmaServices()
        {
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IContentDialogService, ContentDialogService>();
            services.AddSingleton<IOverlayService, OverlayService>();
            services.AddSingleton<IInfoBarService, InfoBarService>();
            services.AddSingleton<IFileDialogService, FileDialogService>();
            services.AddSingleton<IFolderDialogService, FolderDialogService>();
        }

        /// <summary>
        /// Registers the settings, as loaded before the container was built.
        /// </summary>
        /// <param name="settings">The loaded settings.</param>
        public void AddAppSettings(ConfigLoadResult<AppSettings> settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            services.AddSingleton(settings.Config);
        }

        /// <summary>
        /// Registers whether this start is the very first one.
        /// </summary>
        /// <param name="firstRun">What <see cref="FirstRunState.Detect(string)"/> answered before the settings were read.</param>
        /// <remarks>
        /// Before <see cref="AddShell"/>, whose fallback — not a first run — only applies when this was not called.
        /// </remarks>
        public void AddFirstRun(FirstRunState firstRun)
        {
            ArgumentNullException.ThrowIfNull(firstRun);

            services.AddSingleton(firstRun);
        }

        /// <summary>
        /// Registers where the session is kept: what the editor showed when it closed, for the next start.
        /// </summary>
        /// <param name="sessionFilePath">The session file.</param>
        /// <param name="lockFilePath">The file the instance that owns the session holds open.</param>
        /// <remarks>
        /// The paths are the composition root's to give, as the log's is: a test never touches the user's own session.
        /// </remarks>
        public void AddSession(string sessionFilePath, string lockFilePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sessionFilePath);
            ArgumentException.ThrowIfNullOrWhiteSpace(lockFilePath);

            // One store for the application's life: it holds the session's lock until the container is disposed.
            services.AddSingleton<ISessionStore>(provider => new SessionStore(
                sessionFilePath,
                lockFilePath,
                provider.GetRequiredService<ILogger<SessionStore>>()));

            // One writer of the session while the editor runs, so that a crash loses no more than a few seconds of it.
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<SessionAutosave>();
        }

        /// <summary>
        /// Registers what receives the files other launches hand over, started and stopped with the host.
        /// </summary>
        /// <param name="activeInstanceFilePath">The file naming the instance used last.</param>
        /// <remarks>
        /// One instance under both names: the host runs it, and the composition root tells it which window takes the
        /// files.
        /// </remarks>
        public void AddRunningInstance(string activeInstanceFilePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(activeInstanceFilePath);

            services.AddSingleton(provider => new RunningInstanceService(
                activeInstanceFilePath,
                InstanceEndpoint.ForCurrentProcess(),
                provider.GetRequiredService<ILogger<RunningInstance>>()));
            services.AddHostedService(provider => provider.GetRequiredService<RunningInstanceService>());
        }

        /// <summary>
        /// Routes <see cref="ILogger{TCategoryName}"/> to a daily file under the application-data folder.
        /// </summary>
        /// <param name="logFilePath">The current log file.</param>
        public void AddAppLogging(string logFilePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(logFilePath);

            services.AddLogging(logging =>
            {
                // The generic host installs Console, Debug and EventSource providers. A windowed app
                // has no console to write to, and each of them would compete with the file target.
                logging.ClearProviders();
                logging.SetMinimumLevel(LogLevel.Information);
            });

            services.AddNLogLoggerBuilder(
                AppInfo.AppDataFolderName,
                builder => builder.AddFileTarget(
                    "file",
                    target =>
                    {
                        target.Layout = LoggerProviderBuilder.DefaultLayout;
                        target.FileName = logFilePath;

                        // One file per day, two weeks of history: a desktop editor's log is read when
                        // something went wrong recently.
                        target.ArchiveEvery = FileArchivePeriod.Day;
                        target.MaxArchiveDays = LogRetentionDays;
                    },
                    minLevel: LogLevel.Information));
        }

        /// <summary>
        /// Registers the window, its view-models and the application services.
        /// </summary>
        public void AddShell()
        {
            services.AddSingleton<MainWindow>();
            services.AddSingleton<MainWindowViewModel>();

            // The window's start and close: first run, session restore, autosave, the close's session.
            services.AddSingleton<EditorLifecycle>();
            services.AddSingleton<WorkspaceSession>();

            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<IAppShutdown, AppShutdown>();
            services.AddSingleton<IMessageService, MessageService>();
            services.AddSingleton<IFilePrompts, FilePrompts>();
            services.AddSingleton<IUnsavedChangesPrompt, UnsavedChangesPrompt>();
            services.AddSingleton<StatusMessages>();

            // The window's clipboard, handed over with the dialog hosts; one instance under both names.
            services.AddSingleton<ClipboardService>();
            services.AddSingleton<IClipboardService>(provider => provider.GetRequiredService<ClipboardService>());

            // One session for every pane: the status bar shows one mode, the one of the pane that has
            // the keyboard. Each engine belongs to its editor control, not to the container.
            services.AddSingleton<IVimSession, VimSession>();

            // What every pane's engine shares — registers, last search, last find — as Vim's are the
            // editor's rather than a window's.
            services.AddSingleton<VimSharedState>();

            // One registry, one editor area, one status bar: they are the window's own state, and a
            // second registry would be a second answer to "is this file already open".
            services.AddSingleton<DocumentRegistry>();

            // Follows the registry's files on the disk while the editor runs.
            services.AddSingleton<DiskChangeWatcher>();
            services.AddSingleton<IDocumentService, DocumentService>();
            services.AddSingleton<EditorPreferences>();
            services.AddSingleton<ShellPreferences>();

            // What the panes' engines hand over — ex commands and window commands — carried out on whichever editor
            // area is passed in: the handlers hold none, so they are built as any other service.
            services.AddSingleton<ExCommandHandler>();
            services.AddSingleton<WindowCommandHandler>();

            // Files picked, dropped or named on a command line, opened into whichever editor area is passed in.
            services.AddSingleton<FileIntake>();
            services.AddSingleton<WorkspaceViewModel>();

            // The panel on the right of the panes and what it can hold: one for the window, as the panel is.
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<ILinkLauncher, LinkLauncher>();
            services.AddSingleton<MarkdownPreviewViewModel>();
            services.AddSingleton<HexPanelViewModel>();
            services.AddSingleton<SidePanelViewModel>();
            services.AddSingleton<IFileExplorerPrompts, FileExplorerPrompts>();

            // The recycle bin on Windows, the freedesktop trash on Linux, none elsewhere: decided once, here.
            services.AddSingleton(_ => TrashService.ForCurrentPlatform());
            services.AddSingleton<FileExplorerViewModel>();
            services.AddSingleton<StatusBarViewModel>();
            services.AddSingleton<ToolsViewModel>();

            // Built once: the grammar index is parsed when it is built, and it does not change.
            services.AddSingleton<LanguageCatalog>();
            services.AddSingleton<ILanguagePicker, LanguagePicker>();
            services.AddSingleton<IEncodingPicker, EncodingPicker>();
            services.AddSingleton<IConfirmationPrompt, ConfirmationPrompt>();
            services.AddSingleton<IBinaryFilePrompt, BinaryFilePrompt>();
            services.AddSingleton<ISettingsWriter, SettingsWriter>();
            services.AddSingleton<SettingsMenuViewModel>();
            services.AddSingleton<IAboutDialogService, AboutDialogService>();
            services.AddSingleton<IHelpDialogService, HelpDialogService>();

            // One for the session: it follows every change the menu makes, and the settings page shows it
            // whenever the rail goes back to it.
            services.AddSingleton<PreferencesViewModel>();
            services.AddSingleton<ShellViewModel>();

            // Shown once at most, so one view-model for the session; not a first run unless the composition
            // root said so.
            services.TryAddSingleton(FirstRunState.Returning);
            services.AddSingleton<FirstRunViewModel>();
            services.AddSingleton<IFirstRunDialogService, FirstRunDialogService>();

            // The safety net. One instance under both names: the composition root hands the concrete one
            // the window's dialog host, and everything else reports through the interface.
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<UnhandledErrorReporter>();
            services.AddSingleton<IUnhandledErrorReporter>(provider => provider.GetRequiredService<UnhandledErrorReporter>());
        }
    }
}
