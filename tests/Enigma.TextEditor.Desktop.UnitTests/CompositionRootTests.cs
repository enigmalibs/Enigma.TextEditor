using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Avalonia.Desktop.Services;
using Enigma.TextEditor.Core.Configuration;
using Enigma.TextEditor.Core.Instances;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests;

/// <summary>
/// Guards the composition root. A missing registration is invisible until the feature that needs it
/// is used, which is exactly the kind of failure a build should catch.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class CompositionRootTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData(typeof(INavigationService))]
    [InlineData(typeof(IContentDialogService))]
    [InlineData(typeof(IOverlayService))]
    [InlineData(typeof(IInfoBarService))]
    [InlineData(typeof(IFileDialogService))]
    [InlineData(typeof(IFolderDialogService))]
    [InlineData(typeof(IThemeService))]
    [InlineData(typeof(IAppShutdown))]
    [InlineData(typeof(MainWindowViewModel))]
    [InlineData(typeof(WorkspaceViewModel))]
    [InlineData(typeof(SidePanelViewModel))]
    [InlineData(typeof(ExCommandHandler))]
    [InlineData(typeof(WindowCommandHandler))]
    [InlineData(typeof(FileIntake))]
    [InlineData(typeof(StatusBarViewModel))]
    [InlineData(typeof(IDocumentService))]
    [InlineData(typeof(ToolsViewModel))]
    [InlineData(typeof(LanguageCatalog))]
    [InlineData(typeof(ILanguagePicker))]
    [InlineData(typeof(IEncodingPicker))]
    [InlineData(typeof(IConfirmationPrompt))]
    [InlineData(typeof(IBinaryFilePrompt))]
    [InlineData(typeof(ISettingsWriter))]
    [InlineData(typeof(SettingsMenuViewModel))]
    [InlineData(typeof(IAboutDialogService))]
    [InlineData(typeof(IHelpDialogService))]
    [InlineData(typeof(PreferencesViewModel))]
    [InlineData(typeof(ShellViewModel))]
    [InlineData(typeof(FirstRunViewModel))]
    [InlineData(typeof(IFirstRunDialogService))]
    [InlineData(typeof(IUnhandledErrorReporter))]
    [InlineData(typeof(ISessionStore))]
    [InlineData(typeof(SessionAutosave))]
    [InlineData(typeof(DiskChangeWatcher))]
    [InlineData(typeof(EditorLifecycle))]
    [InlineData(typeof(WorkspaceSession))]
    [InlineData(typeof(IClipboardService))]
    public void TheContainer_ResolvesEveryService(Type serviceType)
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = BuildHost(folder);

            Assert.NotNull(host.Services.GetRequiredService(serviceType));
        });
    }

    [Fact]
    public void TheSafetyNet_IsOneInstance_UnderBothNames()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = BuildHost(folder);

            // RegisterHosts hands the concrete one the dialog host; the hooks report through the interface.
            Assert.Same(
                host.Services.GetRequiredService<UnhandledErrorReporter>(),
                host.Services.GetRequiredService<IUnhandledErrorReporter>());
        });
    }

    [Fact]
    public void TheClipboardService_IsOneInstance_UnderBothNames_AndTakesTheWindowsClipboard()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            using IHost host = BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            window.DataContext = host.Services.GetRequiredService<MainWindowViewModel>();
            IClipboardService clipboard = host.Services.GetRequiredService<IClipboardService>();

            Assert.Same(host.Services.GetRequiredService<ClipboardService>(), clipboard);
            await Assert.ThrowsAsync<InvalidOperationException>(() => clipboard.SetTextAsync("too early"));

            App.RegisterHosts(host.Services, window);
            window.Show();
            await clipboard.SetTextAsync(@"C:\work\notes.md");

            Assert.Equal(
                @"C:\work\notes.md",
                await UiWait.ValueAsync(() => window.Clipboard!.TryGetTextAsync(), text => text == @"C:\work\notes.md"));
            window.Close();
        });
    }

    [Fact]
    public void TheMainWindow_IsComposedAndItsHostsRegister()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            window.DataContext = host.Services.GetRequiredService<MainWindowViewModel>();

            App.RegisterHosts(host.Services, window);

            Assert.Equal("Enigma Text Editor", window.Title);
        });
    }

    [Fact]
    public void TheMainWindow_HasAMenuBarAContentAreaAndAStatusBar()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            window.DataContext = host.Services.GetRequiredService<MainWindowViewModel>();
            window.Show();

            Menu menu = Assert.IsType<Menu>(window.MenuBar);
            MenuItem file = Assert.IsType<MenuItem>(menu.Items[0]);
            MenuItem exit = Assert.IsType<MenuItem>(file.Items[^1]);

            Assert.Equal("_File", file.Header);
            Assert.Equal("E_xit", exit.Header);
            Assert.NotNull(window.FindControl<ShellStatusBar>("MainStatusBar"));

            window.Close();
        });
    }

    [Fact]
    public void Exit_AsksTheApplicationToClose()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            FakeAppShutdown shutdown = new();
            using IHost host = BuildHost(folder);
            MainWindowViewModel viewModel = new(
                host.Services.GetRequiredService<WorkspaceViewModel>(),
                host.Services.GetRequiredService<FileExplorerViewModel>(),
                host.Services.GetRequiredService<StatusBarViewModel>(),
                host.Services.GetRequiredService<ToolsViewModel>(),
                host.Services.GetRequiredService<SettingsMenuViewModel>(),
                host.Services.GetRequiredService<ShellViewModel>(),
                host.Services.GetRequiredService<PreferencesViewModel>(),
                host.Services.GetRequiredService<IAboutDialogService>(),
                host.Services.GetRequiredService<IHelpDialogService>(),
                shutdown,
                host.Services.GetRequiredService<EditorLifecycle>());

            viewModel.ExitCommand.Execute(null);

            Assert.Equal(1, shutdown.ExitRequests);
        });
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public void AHostAskedToStop_ClosesTheWindow_UnlessTheExitIsWhatStopsIt(bool exiting, int requests)
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            FakeAppShutdown shutdown = new();
            using IHost host = BuildHost(folder);
            IHostApplicationLifetime lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
            using CancellationTokenRegistration stopping = App.CloseWhenAskedToStop(lifetime, shutdown);

            if (exiting)
            {
                stopping.Dispose();
            }

            // As a signal does it: from another thread.
            await Task.Run(lifetime.StopApplication, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(requests, shutdown.ExitRequests);
        });
    }

    [Fact]
    public void TheHostsEnd_DisposesTheExplorerAndTheSettingsWriter()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            IHost host = BuildHost(folder);
            FileExplorerViewModel explorer = host.Services.GetRequiredService<FileExplorerViewModel>();
            ISettingsWriter settings = host.Services.GetRequiredService<ISettingsWriter>();
            folder.Write("a.txt", "x");

            host.Dispose();
            await explorer.OpenFolderAsync(folder.Root);

            Assert.Empty(explorer.Roots);
            await Assert.ThrowsAsync<ObjectDisposedException>(settings.SaveAsync);
        });
    }

    [Fact]
    public void TheHost_NamesThisInstanceWhileItRuns_AndHandsItsFilesToTheWindow()
    {
        using TempFolder folder = new();
        string pointer = folder.PathOf(AppPaths.ActiveInstanceFileName);

        fixture.RunAsync(async () =>
        {
            CancellationToken token = TestContext.Current.CancellationToken;
            using IHost host = BuildHost(folder);
            Assert.False(File.Exists(pointer));

            await host.StartAsync(token);
            InstanceEndpoint endpoint = Assert.IsType<InstanceEndpoint>(ActiveInstanceFile.TryRead(pointer));
            Assert.Equal(Environment.ProcessId, endpoint.ProcessId);

            // Before there is a window, the launch is told to open them itself.
            Assert.False(await InstanceClient.TryForwardAsync(endpoint.PipeName, ["/a.txt"], cancellationToken: token));

            TaskCompletionSource<IReadOnlyList<string>> received = new();
            host.Services.GetRequiredService<RunningInstanceService>().HandFilesTo(received.TrySetResult);
            Assert.True(await InstanceClient.TryForwardAsync(endpoint.PipeName, ["/a.txt"], cancellationToken: token));
            Assert.Equal(["/a.txt"], await received.Task);

            await host.StopAsync(token);
            Assert.False(File.Exists(pointer));
            Assert.False(await InstanceClient.TryForwardAsync(endpoint.PipeName, ["/a.txt"], cancellationToken: token));
        });
    }

    [Fact]
    public void WithoutAFirstRunState_TheContainerSaysItIsNotAFirstRun()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = BuildHost(folder);

            Assert.Same(FirstRunState.Returning, host.Services.GetRequiredService<FirstRunState>());
        });
    }

    [Fact]
    public void AFirstRunState_FromTheCompositionRoot_IsTheOneRegistered()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = BuildHost(folder, FirstRunState.First);

            Assert.Same(FirstRunState.First, host.Services.GetRequiredService<FirstRunState>());
        });
    }

    private static IHost BuildHost(TempFolder folder, FirstRunState? firstRun = null)
    {
        // Never the user's own settings file, and never their log.
        ConfigLoadResult<AppSettings> settings = SettingsLoader.Load(folder.PathOf(AppPaths.SettingsFileName));

        return App.BuildHost(
            Application.Current!,
            settings,
            folder.PathOf("app.log"),
            folder.PathOf(AppPaths.SessionFileName),
            folder.PathOf(AppPaths.SessionLockFileName),
            folder.PathOf(AppPaths.ActiveInstanceFileName),
            firstRun);
    }
}
