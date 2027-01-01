using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Enigma.TextEditor.Desktop.ViewModels;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// The Markdown preview's minimap, which counts in characters of the text rather than in pixels.
/// </summary>
/// <remarks>
/// Only the blocks near the screen are built, and the list takes their average height for all the others: its extent
/// changes with each scroll, and a window drawn from it would change size and slip from under the pointer. How much text
/// there is before a block is known for all of them, and is a fair measure of how tall they are.
/// </remarks>
internal sealed class MarkdownMinimapScroller : MinimapScroller
{
    // Once a block is on screen, its real height can put the place pointed at elsewhere; the second time it stays.
    private const int MaximumPasses = 3;

    private readonly ItemsControl _blocks;

    // Where the map was last pressed, until the view goes there.
    private (double Start, double Length)? _asked;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownMinimapScroller"/> class, listening to the map from now on.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <param name="keyboard">What a press on the map gives the keyboard to.</param>
    /// <param name="blocks">The list of the blocks, whose data context is the preview.</param>
    public MarkdownMinimapScroller(EditorMinimap map, InputElement keyboard, ItemsControl blocks)
        : base(map, keyboard)
        => _blocks = blocks ?? throw new ArgumentNullException(nameof(blocks));

    private MarkdownPreviewViewModel? Preview => _blocks.DataContext as MarkdownPreviewViewModel;

    /// <inheritdoc />
    protected override (double Start, double End) PartOnScreen(ScrollViewer scroll)
    {
        if (Preview is not { Blocks.Count: > 0 } preview)
        {
            return (0, 1);
        }

        double bottom = scroll.Viewport.Height;
        double start = 1;
        double end = 0;

        foreach (Control container in _blocks.GetRealizedContainers())
        {
            int index = _blocks.IndexFromContainer(container);

            if (!container.IsVisible
                || (index < 0)
                || (index >= preview.Blocks.Count)
                || (container.Bounds.Height <= 0)
                || (container.TranslatePoint(default, scroll) is not { } origin)
                || (origin.Y >= bottom)
                || ((origin.Y + container.Bounds.Height) <= 0))
            {
                continue;
            }

            start = Math.Min(start, preview.ShareAt(index, -origin.Y / container.Bounds.Height));
            end = Math.Max(end, preview.ShareAt(index, (bottom - origin.Y) / container.Bounds.Height));
        }

        // Nothing is laid out yet.
        return start <= end ? (start, end) : (0, 1);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Posted behind the pointer's moves, so that only the last of those waiting is gone to: building the blocks of a far
    /// place takes longer than the next move does to arrive, and the view would trail behind the pointer.
    /// </remarks>
    protected override void ScrollTo(ScrollViewer scroll, double start, double length)
    {
        bool isPosted = _asked is not null;
        _asked = (start, length);

        if (!isPosted)
        {
            Dispatcher.UIThread.Post(() => GoToAsked(scroll), DispatcherPriority.Background);
        }
    }

    private void GoToAsked(ScrollViewer scroll)
    {
        if (_asked is not ({ } start, { } length))
        {
            return;
        }

        _asked = null;

        if (Preview is not { Blocks.Count: > 0 } preview)
        {
            return;
        }

        if (start <= 0)
        {
            SetTop(scroll, 0);
        }
        else if ((start + length) >= 1)
        {
            BringToMiddle(scroll, preview.Blocks.Count - 1, 1);
            SetTop(scroll, double.PositiveInfinity);
        }
        else
        {
            (int index, double within) = preview.PlaceAt(start + (length / 2));
            BringToMiddle(scroll, index, within);
        }
    }

    private void BringToMiddle(ScrollViewer scroll, int index, double within)
    {
        if (_blocks.ContainerFromIndex(index) is null)
        {
            _blocks.ScrollIntoView(index);
        }

        for (int pass = 0; pass < MaximumPasses; pass++)
        {
            if ((_blocks.ContainerFromIndex(index) is not { } container)
                || (container.TranslatePoint(new Point(0, container.Bounds.Height * within), scroll) is not { } place))
            {
                return;
            }

            double before = scroll.Offset.Y;
            SetTop(scroll, before + place.Y - (scroll.Viewport.Height / 2));

            if (Math.Abs(scroll.Offset.Y - before) < 0.5)
            {
                return;
            }

            scroll.UpdateLayout();
        }
    }
}
