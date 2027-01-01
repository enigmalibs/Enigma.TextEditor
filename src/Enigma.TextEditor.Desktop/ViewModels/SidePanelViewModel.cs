using System;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// The panel on the right of the panes: one view of the active document at a time.
/// </summary>
/// <remarks>
/// <para>
/// Hiding and closing are two things. Hidden, the panel keeps its view and the place in it, for the same button to bring
/// back; closed, it lets go of both. Either way nothing is on screen, and nothing is worked out.
/// </para>
/// <para>
/// It opens only when asked to, and is closed at every start.
/// </para>
/// </remarks>
public sealed class SidePanelViewModel : ObservableObject
{
    private EditorTabViewModel? _tab;

    /// <summary>
    /// Initializes a new instance of the <see cref="SidePanelViewModel"/> class, closed.
    /// </summary>
    /// <param name="markdown">The Markdown preview.</param>
    /// <param name="hex">The hex view.</param>
    public SidePanelViewModel(MarkdownPreviewViewModel markdown, HexPanelViewModel hex)
    {
        Markdown = markdown ?? throw new ArgumentNullException(nameof(markdown));
        Hex = hex ?? throw new ArgumentNullException(nameof(hex));
        ToggleMarkdownCommand = new RelayCommand(() => IsMarkdownShown = !IsMarkdownShown, () => CanToggleMarkdown);
        ToggleHexCommand = new RelayCommand(() => IsHexShown = !IsHexShown, () => CanToggleHex);
        HideCommand = new RelayCommand(Hide, () => IsShown);
        CloseCommand = new RelayCommand(Close, () => Content != SidePanelContent.None);
    }

    /// <summary>
    /// Gets the Markdown preview.
    /// </summary>
    public MarkdownPreviewViewModel Markdown { get; }

    /// <summary>
    /// Gets the hex view.
    /// </summary>
    public HexPanelViewModel Hex { get; }

    /// <summary>
    /// Gets what the panel holds, on screen or hidden.
    /// </summary>
    public SidePanelContent Content { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether the panel is on screen.
    /// </summary>
    public bool IsShown { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the name of what the panel holds, for its header.
    /// </summary>
    public string Title => Content switch
    {
        SidePanelContent.Markdown => "Markdown Preview",
        SidePanelContent.Hex => "Hex View",
        _ => string.Empty,
    };

    /// <summary>
    /// Gets a value indicating whether the panel holds the Markdown preview, on screen or hidden.
    /// </summary>
    public bool IsMarkdown => Content == SidePanelContent.Markdown;

    /// <summary>
    /// Gets or sets a value indicating whether the Markdown preview is on screen. Setting it opens the preview, in the
    /// place of any other view, or hides the panel.
    /// </summary>
    public bool IsMarkdownShown
    {
        get => IsShown && IsMarkdown;
        set => Turn(SidePanelContent.Markdown, value);
    }

    /// <summary>
    /// Gets a value indicating whether the Markdown preview can be shown for the active document, or hidden.
    /// </summary>
    public bool CanToggleMarkdown => IsMarkdownShown || MarkdownPreviewViewModel.CanShow(_tab?.Document);

    /// <summary>
    /// Gets a value indicating whether the panel holds the hex view, on screen or hidden.
    /// </summary>
    public bool IsHex => Content == SidePanelContent.Hex;

    /// <summary>
    /// Gets or sets a value indicating whether the hex view is on screen. Setting it opens the view, in the place of any
    /// other one, or hides the panel.
    /// </summary>
    public bool IsHexShown
    {
        get => IsShown && IsHex;
        set => Turn(SidePanelContent.Hex, value);
    }

    /// <summary>
    /// Gets a value indicating whether the hex view can be shown for the active document, or hidden.
    /// </summary>
    public bool CanToggleHex => IsHexShown || HexPanelViewModel.CanShow(_tab?.Document);

    /// <summary>
    /// Gets <em>View → Hex View</em>.
    /// </summary>
    public RelayCommand ToggleHexCommand { get; }

    /// <summary>
    /// Gets <em>View → Markdown Preview</em>.
    /// </summary>
    public RelayCommand ToggleMarkdownCommand { get; }

    /// <summary>
    /// Gets the command that takes the panel off screen and keeps its view.
    /// </summary>
    public RelayCommand HideCommand { get; }

    /// <summary>
    /// Gets the command that closes the panel.
    /// </summary>
    public RelayCommand CloseCommand { get; }

    /// <summary>
    /// Goes over to another tab: the one whose document the editor is on.
    /// </summary>
    /// <param name="tab">The tab, or <see langword="null"/> for none.</param>
    public void Follow(EditorTabViewModel? tab)
    {
        bool isAnotherDocument = !ReferenceEquals(tab?.Document, _tab?.Document);

        if (isAnotherDocument && (_tab is not null))
        {
            _tab.Document.PropertyChanged -= OnDocumentPropertyChanged;
        }

        _tab = tab;

        if (!isAnotherDocument)
        {
            return;
        }

        if (tab is not null)
        {
            tab.Document.PropertyChanged += OnDocumentPropertyChanged;
        }

        Markdown.Follow(tab?.Document);
        Markdown.StartAt(tab?.CaretOffset ?? 0);
        Hex.Follow(tab?.Document);
        RefreshOpeners();
    }

    private void Turn(SidePanelContent content, bool isOn)
    {
        if (isOn == (IsShown && (Content == content)))
        {
            return;
        }

        if (isOn)
        {
            Open(content);
        }
        else
        {
            Hide();
        }
    }

    private void Open(SidePanelContent content)
    {
        if (Content != content)
        {
            CloseContent();
            Content = content;
        }

        switch (content)
        {
            case SidePanelContent.Markdown:
                // Not where it was left: it was closed since, or its document is another one.
                if (Markdown.Blocks.Count == 0)
                {
                    Markdown.StartAt(_tab?.CaretOffset ?? 0);
                }

                Markdown.Show();
                break;

            case SidePanelContent.Hex:
                Hex.Show();
                break;
        }

        IsShown = true;
        RefreshOpeners();
    }

    private void Hide()
    {
        // Off screen before its view lets go of anything: whoever has to take the keyboard back from the panel can still
        // see that it was there.
        IsShown = false;
        Markdown.Hide();
        Hex.Hide();
        RefreshOpeners();
    }

    private void Close()
    {
        IsShown = false;
        CloseContent();
        Content = SidePanelContent.None;
        RefreshOpeners();
    }

    private void CloseContent()
    {
        Markdown.Close();
        Hex.Close();
    }

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DocumentViewModel.Language))
        {
            RefreshOpeners();
        }
    }

    private void RefreshOpeners()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(IsMarkdown));
        OnPropertyChanged(nameof(IsMarkdownShown));
        OnPropertyChanged(nameof(CanToggleMarkdown));
        OnPropertyChanged(nameof(IsHex));
        OnPropertyChanged(nameof(IsHexShown));
        OnPropertyChanged(nameof(CanToggleHex));
        ToggleMarkdownCommand.NotifyCanExecuteChanged();
        ToggleHexCommand.NotifyCanExecuteChanged();
        HideCommand.NotifyCanExecuteChanged();
        CloseCommand.NotifyCanExecuteChanged();
    }
}
