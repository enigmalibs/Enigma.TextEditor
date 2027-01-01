using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Configuration;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.Extensions;
using Enigma.TextEditor.Desktop.Services;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// The settings page: every setting, grouped by what it acts on, with the full range each one allows —
/// the editor's font among them.
/// </summary>
/// <remarks>
/// <para>
/// It changes nothing itself. Every change goes through <see cref="SettingsMenuViewModel"/>, which
/// applies it and writes it, so the menu and the page are two views of the same preferences.
/// </para>
/// <para>
/// The values are read from the settings each time, and all of them are announced again whenever any
/// preference changes — from the menu, the zoom keys or the page itself — so the page never shows a
/// stale value. The setters do not await the write: a binding has nowhere to return it to,
/// the change is applied before the write begins, and the writer reports its own failures.
/// </para>
/// </remarks>
public sealed class PreferencesViewModel : ObservableObject
{
    /// <summary>
    /// What the font list calls "no choice": the built-in monospace family.
    /// </summary>
    public const string DefaultFontLabel = "Default";

    private readonly IConfig<AppSettings> _settings;
    private readonly SettingsMenuViewModel _menu;

    // Set while every value is announced again, so a control that writes back what it was just told
    // does not start a change of its own.
    private bool _announcing;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesViewModel"/> class.
    /// </summary>
    /// <param name="settings">The settings, which the values are read from.</param>
    /// <param name="menu">Applies and writes every change.</param>
    public PreferencesViewModel(IConfig<AppSettings> settings, SettingsMenuViewModel menu)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _menu = menu ?? throw new ArgumentNullException(nameof(menu));

        ResetCommand = new AsyncRelayCommand(_menu.ResetAsync);

        // Both are container singletons: the subscription lives as long as the menu does.
        _menu.Changed += OnPreferencesChanged;
    }

    /// <summary>
    /// Gets the families the editor's text can be drawn in: <see cref="DefaultFontLabel"/>, then this
    /// machine's monospace faces, then the saved family if the machine does not have it.
    /// </summary>
    /// <remarks>
    /// Read from the machine on first read rather than in the constructor: it needs a font manager, and the container is
    /// resolved where there is no Avalonia platform behind it. Measuring every installed face takes a while — half a
    /// second for some hundreds of them — so it is done away from the UI thread, and until then the list holds the
    /// default and the saved family. The saved one is always there, so the dropdown shows it rather than nothing.
    /// </remarks>
    public IReadOnlyList<string> Fonts
    {
        get
        {
            if (field is null)
            {
                field = BuildFontList([]);
                ListInstalledFontsAsync().Forget();
            }

            return field;
        }
        private set => SetProperty(ref field, value);
    }

    /// <summary>
    /// Gets or sets the family the editor's text is drawn in, as the font list writes it.
    /// </summary>
    public string EditorFont
    {
        get => string.IsNullOrWhiteSpace(Value.EditorFontFamily) ? DefaultFontLabel : Value.EditorFontFamily;
        set
        {
            // Null when the dropdown loses its selection, which is not a choice.
            if (value is null)
            {
                return;
            }

            string family = string.Equals(value, DefaultFontLabel, StringComparison.Ordinal) ? string.Empty : value;

            if (!string.Equals(family, Value.EditorFontFamily, StringComparison.Ordinal) && !_announcing)
            {
                _menu.SetFontFamilyAsync(family).Forget();
            }
        }
    }

    /// <summary>
    /// Gets or sets the editor's font size: the one the zoom keys change.
    /// </summary>
    public int EditorFontSize
    {
        get => Value.EditorFontSize;
        set
        {
            if ((value != Value.EditorFontSize) && !_announcing)
            {
                _menu.SetFontSizeAsync(value).Forget();
            }
        }
    }

    /// <summary>
    /// Gets the themes to choose between.
    /// </summary>
    public IReadOnlyList<AppTheme> Themes { get; } = [AppTheme.System, AppTheme.Light, AppTheme.Dark];

    /// <summary>
    /// Gets the line terminators a new file can be written with.
    /// </summary>
    public IReadOnlyList<LineEndingStyle> LineEndings { get; } = [LineEndingStyle.Lf, LineEndingStyle.CrLf];

    /// <summary>
    /// Gets the command that puts every preference back to its default.
    /// </summary>
    public AsyncRelayCommand ResetCommand { get; }

    /// <summary>
    /// Gets or sets the theme the window is painted in.
    /// </summary>
    public AppTheme Theme
    {
        get => Value.Theme;
        set
        {
            if ((value != Value.Theme) && !_announcing)
            {
                _menu.SetThemeAsync(value).Forget();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the text, the hex view and the Markdown preview have a minimap
    /// beside them, rather than a vertical scrollbar.
    /// </summary>
    public bool ShowMinimap
    {
        get => Value.ShowMinimap;
        set
        {
            if ((value != Value.ShowMinimap) && !_announcing)
            {
                _menu.SetMinimapAsync(value).Forget();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether long lines wrap.
    /// </summary>
    public bool WordWrap
    {
        get => Value.WordWrap;
        set
        {
            if ((value != Value.WordWrap) && !_announcing)
            {
                _menu.SetWordWrapAsync(value).Forget();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether Vim drives the editors.
    /// </summary>
    public bool VimEnabled
    {
        get => Value.VimEnabled;
        set
        {
            if ((value != Value.VimEnabled) && !_announcing)
            {
                _menu.SetVimEnabledAsync(value).Forget();
            }
        }
    }

    /// <summary>
    /// Gets or sets how far a resize key moves a splitter, in percent of the split.
    /// </summary>
    public int PaneResizeStep
    {
        get => Value.PaneResizeStep;
        set
        {
            if ((value != Value.PaneResizeStep) && !_announcing)
            {
                _menu.SetPaneResizeStepAsync(value).Forget();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether a new file is indented with tabs rather than spaces.
    /// </summary>
    public bool IndentWithTabs
    {
        get => Value.IndentWithTabs;
        set
        {
            if ((value != Value.IndentWithTabs) && !_announcing)
            {
                _menu.SetDefaultIndentationAsync(value, Value.IndentSize).Forget();
            }
        }
    }

    /// <summary>
    /// Gets or sets how many columns one level of a new file's indentation is.
    /// </summary>
    public int IndentSize
    {
        get => Value.IndentSize;
        set
        {
            if ((value != Value.IndentSize) && !_announcing)
            {
                _menu.SetDefaultIndentationAsync(Value.IndentWithTabs, value).Forget();
            }
        }
    }

    /// <summary>
    /// Gets or sets the line terminator a new file is written with.
    /// </summary>
    public LineEndingStyle DefaultLineEnding
    {
        get => Value.DefaultLineEnding;
        set
        {
            if ((value != Value.DefaultLineEnding) && !_announcing)
            {
                _menu.SetDefaultLineEndingAsync(value).Forget();
            }
        }
    }

    private AppSettings Value => _settings.Value;

    private async Task ListInstalledFontsAsync()
    {
        Fonts = BuildFontList(await Task.Run(MonospaceFonts.InstalledNames));

        // The dropdown drops its selection with the list it was made in.
        OnPropertyChanged(nameof(EditorFont));
    }

    private List<string> BuildFontList(IReadOnlyList<string> installed)
    {
        string saved = Value.EditorFontFamily;
        List<string> fonts = [DefaultFontLabel, .. installed];

        if (!string.IsNullOrWhiteSpace(saved) && !fonts.Contains(saved, StringComparer.Ordinal))
        {
            fonts.Add(saved);
        }

        return fonts;
    }

    private void OnPreferencesChanged(object? sender, EventArgs e)
    {
        _announcing = true;

        try
        {
            OnPropertyChanged(nameof(EditorFont));
            OnPropertyChanged(nameof(EditorFontSize));
            OnPropertyChanged(nameof(Theme));
            OnPropertyChanged(nameof(ShowMinimap));
            OnPropertyChanged(nameof(WordWrap));
            OnPropertyChanged(nameof(VimEnabled));
            OnPropertyChanged(nameof(PaneResizeStep));
            OnPropertyChanged(nameof(IndentWithTabs));
            OnPropertyChanged(nameof(IndentSize));
            OnPropertyChanged(nameof(DefaultLineEnding));
        }
        finally
        {
            _announcing = false;
        }
    }
}
