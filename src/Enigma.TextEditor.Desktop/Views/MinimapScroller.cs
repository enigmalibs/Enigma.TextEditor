using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// What makes a minimap stand in for the vertical scrollbar of a scroll viewer: it tells the map which part is on
/// screen, scrolls to where the map is pressed, and passes the wheel on.
/// </summary>
/// <remarks>
/// One per map, for the map's life. It counts in pixels, as every scroll viewer here does: the editor's text area scrolls
/// itself, but by pixels too. The mark on the map is not its business: only the view knows what it is of.
/// </remarks>
internal sealed class MinimapScroller
{
    /// <summary>
    /// The vertical scrollbar for the minimap setting: hidden while the minimap stands in for it, shown when needed
    /// otherwise. Hidden, it still scrolls with the wheel and the keyboard.
    /// </summary>
    public static readonly IValueConverter ScrollBarFor =
        new FuncValueConverter<bool, ScrollBarVisibility>(minimap => minimap ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Auto);

    // What a scroll viewer scrolls by for a notch of the wheel, over content that does not say.
    private const double DefaultWheelStep = 50;

    private readonly EditorMinimap _map;
    private readonly InputElement? _keyboard;
    private ScrollViewer? _scroll;

    /// <summary>
    /// Initializes a new instance of the <see cref="MinimapScroller"/> class, listening to the map from now on.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <param name="keyboard">
    /// What a press on the map gives the keyboard to, as a press on a scrollbar inside it would; <see langword="null"/>
    /// to leave the keyboard where it is.
    /// </param>
    public MinimapScroller(EditorMinimap map, InputElement? keyboard = null)
    {
        _map = map ?? throw new ArgumentNullException(nameof(map));
        _keyboard = keyboard;
        _map.ScrollRequested += OnScrollRequested;

        // Handled events too: the map takes the press it scrolls for.
        _map.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);
        _map.PointerWheelChanged += OnPointerWheelChanged;
    }

    /// <summary>
    /// Raised once the map has been told which part is on screen: a scroll, a longer content, a taller view.
    /// </summary>
    public event EventHandler? Reported;

    /// <summary>
    /// Attaches the map to what it scrolls.
    /// </summary>
    /// <param name="scroll">The scroll viewer, or <see langword="null"/> for none.</param>
    public void Attach(ScrollViewer? scroll)
    {
        if (_scroll is not null)
        {
            _scroll.ScrollChanged -= OnScrollChanged;
        }

        _scroll = scroll;

        if (_scroll is not null)
        {
            _scroll.ScrollChanged += OnScrollChanged;
        }

        Report();
    }

    private static double FurthestOffset(ScrollViewer scroll) => Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);

    // Offset, extent and viewport all arrive here.
    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) => Report();

    private void Report()
    {
        double extent = _scroll?.Extent.Height ?? 0;

        if ((_scroll is null) || (extent <= 0))
        {
            // Nothing to scroll: all of it is on screen, which is what a full window says.
            _map.ViewportStart = 0;
            _map.ViewportEnd = 1;
        }
        else
        {
            _map.ViewportStart = Math.Clamp(_scroll.Offset.Y / extent, 0, 1);
            _map.ViewportEnd = Math.Clamp((_scroll.Offset.Y + _scroll.Viewport.Height) / extent, 0, 1);
        }

        Reported?.Invoke(this, EventArgs.Empty);
    }

    private void OnScrollRequested(object? sender, double start)
    {
        if (_scroll is not null)
        {
            ScrollTo(_scroll, start * _scroll.Extent.Height);
        }
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(_map).Properties.IsLeftButtonPressed)
        {
            _keyboard?.Focus(NavigationMethod.Pointer);
        }
    }

    // The wheel over the map scrolls by what the wheel over the content does: the map stands where the scrollbar did, and
    // the scrollbar passed the wheel on.
    private void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (_scroll is null)
        {
            return;
        }

        double step = _scroll.Presenter?.Child is ILogicalScrollable { IsLogicalScrollEnabled: true } content
            ? content.ScrollSize.Height
            : DefaultWheelStep;

        ScrollTo(_scroll, _scroll.Offset.Y - (e.Delta.Y * step));
        e.Handled = true;
    }

    private static void ScrollTo(ScrollViewer scroll, double top)
        => scroll.Offset = new Vector(scroll.Offset.X, Math.Clamp(top, 0, FurthestOffset(scroll)));
}
