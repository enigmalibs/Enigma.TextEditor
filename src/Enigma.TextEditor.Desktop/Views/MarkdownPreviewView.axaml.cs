using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Enigma.TextEditor.Desktop.ViewModels;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// The Markdown preview: the blocks of <see cref="MarkdownPreviewViewModel"/>, or what it says in their place.
/// </summary>
public partial class MarkdownPreviewView : UserControl
{
    private MarkdownPreviewViewModel? _preview;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownPreviewView"/> class.
    /// </summary>
    public MarkdownPreviewView()
    {
        InitializeComponent();
        KeyDown += OnKeyDown;
    }

    /// <summary>
    /// Gives the preview the keyboard, which then scrolls it.
    /// </summary>
    internal void FocusContent() => Scroll.Focus(NavigationMethod.Tab);

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        if (_preview is not null)
        {
            _preview.BlockRequested -= OnBlockRequested;
        }

        _preview = DataContext as MarkdownPreviewViewModel;

        if (_preview is not null)
        {
            _preview.BlockRequested += OnBlockRequested;
        }

        base.OnDataContextChanged(e);
    }

    // Posted: the blocks have only just been put in the list, which has not laid them out yet.
    private void OnBlockRequested(object? sender, int index)
        => Dispatcher.UIThread.Post(() => BringToTop(index), DispatcherPriority.Loaded);

    // From the top when the block is on the first screen anyway: the title above it is worth more than the room below.
    private void BringToTop(int index)
    {
        Scroll.Offset = default;
        Scroll.UpdateLayout();

        if ((index <= 0) || (index >= BlockList.ItemCount) || (BottomOf(index) <= Scroll.Viewport.Height))
        {
            return;
        }

        BlockList.ScrollIntoView(index);

        if (BlockList.ContainerFromIndex(index)?.TranslatePoint(default, Scroll) is { } top)
        {
            Scroll.Offset = new Vector(0, Scroll.Offset.Y + top.Y);
        }
    }

    // Infinity for a block that is not built, which is one further down.
    private double BottomOf(int index)
        => BlockList.ContainerFromIndex(index) is { } container && (container.TranslatePoint(new Point(0, container.Bounds.Height), Scroll) is { } bottom)
            ? bottom.Y
            : double.PositiveInfinity;

    // The scroll viewer itself knows Page Up and Page Down only.
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || (e.KeyModifiers != KeyModifiers.None))
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Up:
                Scroll.LineUp();
                break;

            case Key.Down:
                Scroll.LineDown();
                break;

            case Key.Home:
                Scroll.ScrollToHome();
                break;

            case Key.End:
                Scroll.ScrollToEnd();
                break;

            default:
                return;
        }

        e.Handled = true;
    }
}
