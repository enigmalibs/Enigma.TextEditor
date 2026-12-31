using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Logging.Abstractions;
using Enigma.TextEditor.Core;
using Enigma.TextEditor.Core.Configuration;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Instances;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.Extensions;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Enigma.TextEditor.Desktop;

/// <summary>
/// The application object, and the composition root.
/// </summary>
public partial class App : Application
{
    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // First: a command or a posted callback that throws from here on is caught and shown, not the end
            // of the process. The dispatcher is safe to touch now that the platform is set up; the headless
            // tests never come this way.
            UnhandledExceptionHooks.InstallDispatcher();

            // Before the load, and it has to be: the loader moves an unreadable file aside, which leaves the
            // path absent — asked one line later, a broken file would look like a first run.
            FirstRunState firstRun = FirstRunState.Detect(AppPaths.SettingsFile);

            // Read before the container is built, not from it: the theme has to be right before the
            // window is shown. An unreadable file is moved aside and the defaults are used.
            ConfigLoadResult<AppSettings> settings = SettingsLoader.Load(AppPaths.SettingsFile);
            RequestedThemeVariant = ThemeService.ToVariant(settings.Config.Value.Theme);

            IHost host = BuildHost(this, settings, AppPaths.LogFile, AppPaths.SessionFile, AppPaths.SessionLockFile, firstRun);

            // Started, never run: the Avalonia lifetime owns the message loop; the host only supplies
            // configuration, logging and services.
            host.Start();

            IServiceProvider services = host.Services;
            ILogger<App> logger = services.GetRequiredService<ILogger<App>>();

            // The safety net, as soon as it can be built: anything caught before it was is handed over, and
            // shown once the window has handed it its dialog host.
            IUnhandledErrorReporter errors = services.GetRequiredService<IUnhandledErrorReporter>();
            UnhandledExceptionHooks.Attach(errors);
            desktop.ShutdownRequested += (_, _) => errors.ShutdownStarted();

            if (settings.Failure is not null)
            {
                logger.LogWarning(
                    settings.Failure,
                    "The settings file could not be read; running on defaults. Quarantined to: {QuarantinedFile}. Changes will be discarded: {PersistenceDisabled}.",
                    settings.QuarantinedFilePath ?? "(not moved)",
                    settings.PersistenceDisabled);
            }

            MainWindow window = services.GetRequiredService<MainWindow>();
            MainWindowViewModel viewModel = services.GetRequiredService<MainWindowViewModel>();
            window.DataContext = viewModel;
            RegisterHosts(services, window);

            desktop.MainWindow = window;

            // Posted, so the window is on screen before the welcome dialog of a first start and the first
            // file read, and any dialog either raises has a window to appear in.
            string[] args = desktop.Args ?? [];
            string folder = Environment.CurrentDirectory;
            Dispatcher.UIThread.Post(() => StartAsync(viewModel, args, folder).Forget(UnhandledErrorSource.Startup));
            logger.LogInformation("{DisplayName} {Version} started.", AppInfo.DisplayName, AppInfo.Version);

            // Files another launch hands over — a double-click on a file while this window is open — open here.
            // The window in use is the one they go to, so each activation names this instance as that one.
            RunningInstance instance = RunningInstance.Start(
                AppPaths.ActiveInstanceFile,
                InstanceEndpoint.ForCurrentProcess(),
                files =>
                {
                    Dispatcher.UIThread.Post(() => OpenForwarded(window, viewModel, files));

                    return true;
                },
                services.GetRequiredService<ILogger<RunningInstance>>());
            window.Activated += (_, _) => instance.MarkActiveAsync().Forget();

            CancellationTokenRegistration stopping = CloseWhenAskedToStop(
                services.GetRequiredService<IHostApplicationLifetime>(),
                services.GetRequiredService<IAppShutdown>());

            desktop.Exit += (_, _) =>
            {
                // The exit stops the host itself, and there is no window left to close then.
                stopping.Dispose();
                OnExit(host, logger, instance);
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Builds the host with every application service registered.
    /// </summary>
    /// <param name="application">The running application, which the theme service drives.</param>
    /// <param name="settings">The settings, loaded before the container.</param>
    /// <param name="logFilePath">Where the log is written.</param>
    /// <param name="sessionFilePath">Where the session is kept.</param>
    /// <param name="sessionLockFilePath">The file the instance owning the session holds open.</param>
    /// <param name="firstRun">Whether this is the very first start; not one when omitted.</param>
    /// <returns>The host, not started.</returns>
    internal static IHost BuildHost(
        Application application,
        ConfigLoadResult<AppSettings> settings,
        string logFilePath,
        string sessionFilePath,
        string sessionLockFilePath,
        FirstRunState? firstRun = null)
    {
        ArgumentNullException.ThrowIfNull(application);

        // A desktop app must not depend on its working directory, so configuration is read beside the
        // executable rather than from wherever the process happened to be launched.
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });

        builder.Services.AddSingleton(application);
        builder.Services.AddAppSettings(settings);

        if (firstRun is not null)
        {
            builder.Services.AddFirstRun(firstRun);
        }

        builder.Services.AddAppLogging(logFilePath);
        builder.Services.AddSession(sessionFilePath, sessionLockFilePath);
        builder.Services.AddEnigmaServices();
        builder.Services.AddShell();

        return builder.Build();
    }

    /// <summary>
    /// Hands the window's host controls and storage provider to the Enigma services, its dialog host
    /// to the safety net, and its clipboard to the clipboard service. Has to run before the window is
    /// shown: a service whose host is unregistered throws on first use.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="window">The main window.</param>
    internal static void RegisterHosts(IServiceProvider services, MainWindow window)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(window);

        services.GetRequiredService<IContentDialogService>().RegisterHost(window.HostDialog);
        services.GetRequiredService<IOverlayService>().RegisterHost(window.HostOverlay);
        services.GetRequiredService<IInfoBarService>().RegisterHost(window.HostInfoBar);
        services.GetRequiredService<IFileDialogService>().SetStorageProvider(window.StorageProvider);
        services.GetRequiredService<IFolderDialogService>().SetStorageProvider(window.StorageProvider);
        services.GetRequiredService<UnhandledErrorReporter>().RegisterHost(window.HostDialog);
        services.GetRequiredService<ClipboardService>().SetClipboard(window.Clipboard);
    }

    /// <summary>
    /// Closes the window when the host is asked to stop: by a logout, a system shutdown, <c>kill</c> or Ctrl+C.
    /// </summary>
    /// <param name="lifetime">The host's lifetime.</param>
    /// <param name="shutdown">What closes the window.</param>
    /// <returns>The registration; disposed, the host stops without closing anything.</returns>
    /// <remarks>
    /// The host takes the signal, and by that keeps it from ending the process. Nothing else would then end it: the
    /// message loop is the desktop lifetime's, not the host's. Closed like by any other close, so the session is kept.
    /// </remarks>
    internal static CancellationTokenRegistration CloseWhenAskedToStop(IHostApplicationLifetime lifetime, IAppShutdown shutdown)
    {
        ArgumentNullException.ThrowIfNull(lifetime);
        ArgumentNullException.ThrowIfNull(shutdown);

        // Signals arrive on a thread of their own; the window is the UI thread's.
        return lifetime.ApplicationStopping.Register(() => Dispatcher.UIThread.Post(shutdown.RequestExit));
    }

    // The arguments are looked at on the disk — file, folder or nothing — away from the UI thread, before the start runs.
    private static async Task StartAsync(MainWindowViewModel viewModel, IReadOnlyList<string> args, string folder)
    {
        StartupFiles startup = await Task.Run(() => StartupFiles.Parse(args, folder, File.Exists, Directory.Exists));
        await viewModel.StartAsync(startup);
    }

    // Read against this instance's own folder: the paths came full from the launch that handed them over.
    private static void OpenForwarded(MainWindow window, MainWindowViewModel viewModel, IReadOnlyList<string> files)
    {
        window.BringToFront();
        OpenForwardedAsync(viewModel, files, Environment.CurrentDirectory).Forget();
    }

    private static async Task OpenForwardedAsync(MainWindowViewModel viewModel, IReadOnlyList<string> files, string folder)
    {
        StartupFiles startup = await Task.Run(() => StartupFiles.Parse(files, folder, File.Exists, Directory.Exists));
        await viewModel.OpenForwardedAsync(startup);
    }

    private static void OnExit(IHost host, ILogger<App> logger, RunningInstance instance)
    {
        logger.LogInformation("{DisplayName} is shutting down.", AppInfo.DisplayName);

        // Closing: no cancellation is worth a word now, and a late report must not log through the
        // container disposed below.
        host.Services.GetRequiredService<IUnhandledErrorReporter>().ShutdownStarted();
        UnhandledExceptionHooks.Detach();

        // Resolved before the sequence starts: if it overruns, the work walked away from is the work
        // that disposes the container.
        IFlushableLoggerHandle loggerHandle = host.Services.GetRequiredService<IFlushableLoggerHandle>();

        // The exit handler cannot await; ShutdownSequence runs the asynchronous stop off this thread
        // and bounds the wait, so a stuck step cannot keep the process alive.
        bool finished = ShutdownSequence.Run(
            async cancellationToken =>
            {
                // First, so that no launch hands files to a window that is going.
                await instance.DisposeAsync().ConfigureAwait(false);
                await host.StopAsync(cancellationToken).ConfigureAwait(false);
                host.Dispose();
            },
            ShutdownSequence.DefaultTimeout);

        if (!finished)
        {
            logger.LogWarning(
                "Shutting down did not finish within {Timeout}; the rest was abandoned.",
                ShutdownSequence.DefaultTimeout);

            // The host.Dispose() that normally flushes NLog is part of the abandoned work.
            loggerHandle.Flush();
        }
    }
}
