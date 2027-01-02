using System;
using System.Collections.Generic;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.Services;

namespace Enigma.TextEditor.Desktop.UnitTests.Infrastructure;

/// <summary>
/// Records the themes applied instead of repainting the shared test application.
/// </summary>
internal sealed class FakeThemeService : IThemeService
{
    public event EventHandler? Changed;

    public List<AppTheme> Applied { get; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether the system's theme is the dark one: what is on screen until a theme is
    /// applied, and under <see cref="AppTheme.System"/>.
    /// </summary>
    public bool SystemIsDark
    {
        get;
        set
        {
            field = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool IsDark => (Applied.Count == 0 ? AppTheme.System : Applied[^1]) switch
    {
        AppTheme.Dark => true,
        AppTheme.Light => false,
        _ => SystemIsDark,
    };

    public void Apply(AppTheme theme)
    {
        Applied.Add(theme);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
