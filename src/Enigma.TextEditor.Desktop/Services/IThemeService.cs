using System;
using Enigma.TextEditor.Core.Settings;

namespace Enigma.TextEditor.Desktop.Services;

/// <summary>
/// Applies the theme setting to the running application, and says which theme is on screen.
/// </summary>
public interface IThemeService
{
    /// <summary>
    /// Raised when the theme on screen changes: the setting did, or the system's theme while it is followed.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// Gets a value indicating whether the dark theme is on screen, whether it was asked for or is the system's.
    /// </summary>
    bool IsDark { get; }

    /// <summary>
    /// Repaints the application in the theme asked for.
    /// </summary>
    /// <param name="theme">The theme setting.</param>
    void Apply(AppTheme theme);
}
