using System;
using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Configuration;
using Enigma.TextEditor.Core.Settings;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// How the window is laid out around its page: the menu bar, the navigation bar, the title, the status bar and the
/// corners.
/// </summary>
/// <remarks>
/// The settings in the terms of Enigma.Avalonia.Desktop's shell, which the window binds to. One instance for the window,
/// so a change shows at once.
/// </remarks>
public sealed class ShellPreferences : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ShellPreferences"/> class from the settings.
    /// </summary>
    /// <param name="settings">The settings.</param>
    public ShellPreferences(IConfig<AppSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        Apply(settings.Value);
    }

    /// <summary>
    /// Gets where the menu bar is shown.
    /// </summary>
    public ShellMenuBarPlacement MenuBarPlacement { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the side of the page the navigation bar is on.
    /// </summary>
    public Dock NavigationBarPlacement { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets how the navigation bar draws its entries.
    /// </summary>
    public NavigationDisplayMode NavigationDisplayMode { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether the title is written in the title bar.
    /// </summary>
    public bool ShowTitle { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether the status bar is there all the time.
    /// </summary>
    public bool ShowStatusBar { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the radius of the window's corners, where the application draws the window's frame.
    /// </summary>
    public CornerRadius CornerRadius { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Takes over what the settings say now.
    /// </summary>
    /// <param name="settings">The settings.</param>
    public void Apply(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        MenuBarPlacement = settings.MenuBarPlacement switch
        {
            Core.Settings.MenuBarPlacement.InTitleBar => ShellMenuBarPlacement.InTitleBar,
            _ => ShellMenuBarPlacement.BelowTitleBar,
        };
        NavigationBarPlacement = settings.NavigationBarSide switch
        {
            NavigationBarSide.Right => Dock.Right,
            NavigationBarSide.Top => Dock.Top,
            NavigationBarSide.Bottom => Dock.Bottom,
            _ => Dock.Left,
        };
        NavigationDisplayMode = settings.NavigationBarDisplay switch
        {
            NavigationBarDisplay.SmallIconAndTitle => NavigationDisplayMode.SmallIconWithTitleBeside,
            NavigationBarDisplay.LargeIcon => NavigationDisplayMode.LargeIconWithTooltip,
            NavigationBarDisplay.LargeIconAndTitle => NavigationDisplayMode.LargeIconWithTitleBelow,
            _ => NavigationDisplayMode.SmallIconWithTooltip,
        };
        ShowTitle = settings.ShowWindowTitle;
        ShowStatusBar = settings.ShowStatusBar;
        CornerRadius = new CornerRadius(settings.WindowCornerRadius);
    }
}
