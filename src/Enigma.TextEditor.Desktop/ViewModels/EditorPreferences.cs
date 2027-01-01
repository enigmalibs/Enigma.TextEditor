using System;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Configuration;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.Services;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// How every editor looks: its font, its size and whether long lines wrap.
/// </summary>
/// <remarks>
/// One instance for the whole window, so that every pane follows a change at once.
/// </remarks>
public sealed class EditorPreferences : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EditorPreferences"/> class from the settings.
    /// </summary>
    /// <param name="settings">The settings.</param>
    public EditorPreferences(IConfig<AppSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        FontFamily = FamilyFor(settings.Value.EditorFontFamily);
        FontSize = settings.Value.EditorFontSize;
        WordWrap = settings.Value.WordWrap;
        ShowMinimap = settings.Value.ShowMinimap;
        PaneResizeStep = settings.Value.PaneResizeStep;
    }

    /// <summary>
    /// Gets or sets the editor's font.
    /// </summary>
    public FontFamily FontFamily { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets the editor's font size.
    /// </summary>
    public double FontSize { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets a value indicating whether long lines wrap.
    /// </summary>
    public bool WordWrap { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets a value indicating whether the text, the hex view and the Markdown preview have a minimap
    /// beside them, rather than a vertical scrollbar.
    /// </summary>
    public bool ShowMinimap { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets how far a resize key moves a splitter, in percent of the split.
    /// </summary>
    public int PaneResizeStep { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// The font for a chosen family.
    /// </summary>
    /// <param name="family">The family's name, or an empty one for the built-in family.</param>
    /// <returns>
    /// The family, with the built-in one behind it: a name the machine does not have falls back to a
    /// monospace face rather than to the interface's own.
    /// </returns>
    public static FontFamily FamilyFor(string? family)
        => string.IsNullOrWhiteSpace(family) ? MonospaceFonts.BuiltIn : MonospaceFonts.WithFallback(family);
}
