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
/// itself, but by pixels too. A content whose height is not known counts otherwise (<see cref="PartOnScreen"/> and
/// <see cref="ScrollTo"/>). The mark on the map is not its business: only the view knows what it is of.
/// </remarks>
internal class MinimapScroller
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

    /// <summary>
    /// Tells the map which part is on screen. A scroll, a longer content and a taller view do it by themselves.
    /// </summary>
    public void Report()
    {
        (_map.ViewportStart, _map.ViewportEnd) = _scroll is null ? (0, 1) : PartOnScreen(_scroll);

        Reported?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Works out which part of the content is on screen.
    /// </summary>
    /// <param name="scroll">The scroll viewer.</param>
    /// <returns>Where the part starts and ends, from 0 to 1; all of it when there is nothing to scroll.</returns>
    protected virtual (double Start, double End) PartOnScreen(ScrollViewer scroll)
    {
        double extent = scroll.Extent.Height;

        return extent <= 0
            ? (0, 1)
            : (Math.Clamp(scroll.Offset.Y / extent, 0, 1), Math.Clamp((scroll.Offset.Y + scroll.Viewport.Height) / extent, 0, 1));
    }

    /// <summary>
    /// Scrolls to where the map was pressed.
    /// </summary>
    /// <param name="scroll">The scroll viewer.</param>
    /// <param name="start">Where the part on screen should start, from 0 to 1.</param>
    /// <param name="length">How long the part on screen is, from 0 to 1, as the map was last told.</param>
    protected virtual void ScrollTo(ScrollViewer scroll, double start, double length) => SetTop(scroll, start * scroll.Extent.Height);

    /// <summary>
    /// Scrolls to a height, or as near to it as the content goes.
    /// </summary>
    /// <param name="scroll">The scroll viewer.</param>
    /// <param name="top">The height of the content that should be at the top of the view.</param>
    protected static void SetTop(ScrollViewer scroll, double top)
        => scroll.Offset = new Vector(scroll.Offset.X, Math.Clamp(top, 0, FurthestOffset(scroll)));

    private static double FurthestOffset(ScrollViewer scroll) => Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);

    // Offset, extent and viewport all arrive here.
    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) => Report();

    private void OnScrollRequested(object? sender, double start)
    {
        if (_scroll is not null)
        {
            ScrollTo(_scroll, start, _map.ViewportEnd - _map.ViewportStart);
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

        SetTop(_scroll, _scroll.Offset.Y - (e.Delta.Y * step));
        e.Handled = true;
    }
}
