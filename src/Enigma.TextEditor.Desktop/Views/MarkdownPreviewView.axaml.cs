using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Desktop.ViewModels;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// The Markdown preview: the blocks of <see cref="MarkdownPreviewViewModel"/>, or what it says in their place.
/// </summary>
public partial class MarkdownPreviewView : UserControl
{
    private readonly MarkdownMinimapScroller _minimap;
    private MarkdownPreviewViewModel? _preview;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownPreviewView"/> class.
    /// </summary>
    public MarkdownPreviewView()
    {
        InitializeComponent();
        KeyDown += OnKeyDown;
        BlockList.AddHandler(Button.ClickEvent, OnClick);
        BlockList.AddHandler(MarkdownTextBlock.LinkClickedEvent, OnLinkClicked);
        SetValue(MarkdownBlockView.ImagesProperty, new MarkdownImages());

        _minimap = new MarkdownMinimapScroller(Minimap, Scroll, BlockList);
        _minimap.Attach(Scroll);
    }

    /// <summary>
    /// Gets the minimap beside the blocks.
    /// </summary>
    internal EditorMinimap MinimapControl => Minimap;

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
            _preview.Refreshed -= OnRefreshed;
        }

        _preview = DataContext as MarkdownPreviewViewModel;

        if (_preview is not null)
        {
            _preview.BlockRequested += OnBlockRequested;
            _preview.Refreshed += OnRefreshed;
        }

        base.OnDataContextChanged(e);
    }

    // Posted: the blocks have only just been put in the list, which has not laid them out yet.
    private void OnBlockRequested(object? sender, MarkdownBlockRequest request)
        => Dispatcher.UIThread.Post(() => BringToTop(request), DispatcherPriority.Loaded);

    // A change of the text that changes no height is not a scroll, and the map counts in characters. Posted, as above.
    private void OnRefreshed(object? sender, EventArgs e) => Dispatcher.UIThread.Post(_minimap.Report, DispatcherPriority.Loaded);

    private void OnLinkClicked(object? sender, MarkdownLinkEventArgs e) => _preview?.FollowLinkCommand.Execute(e.Target);

    private void BringToTop(MarkdownBlockRequest request)
    {
        int index = request.Index;

        if (!request.IsExact || (index <= 0))
        {
            Scroll.Offset = default;
            Scroll.UpdateLayout();
        }

        if ((index <= 0) || (index >= BlockList.ItemCount))
        {
            return;
        }

        // From the top when the block is on the first screen anyway: the title above it is worth more than the room below.
        if (!request.IsExact && (BottomOf(index) <= Scroll.Viewport.Height))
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

    // A checkbox clicked, or toggled with Space: the text is made to say what the box now shows. When it cannot, the box
    // goes back, and the preview is about to show what the text has become.
    private void OnClick(object? sender, RoutedEventArgs e)
    {
        if ((e.Source is not MarkdownTaskBox box) || (box.FindAncestorOfType<MarkdownBlockView>()?.DataContext is not MarkdownBlockViewModel block))
        {
            return;
        }

        bool isDone = box.IsChecked == true;

        if (_preview?.SetTask(block, box.Distance, isDone) != true)
        {
            box.IsChecked = !isDone;
        }
    }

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
