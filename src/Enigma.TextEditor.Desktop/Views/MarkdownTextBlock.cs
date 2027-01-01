using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// Running text of the Markdown preview: selectable, with links that can be clicked and images no wider than the text.
/// </summary>
internal sealed class MarkdownTextBlock : SelectableTextBlock
{
    /// <summary>
    /// Defines the <see cref="LinkClicked"/> event.
    /// </summary>
    public static readonly RoutedEvent<MarkdownLinkEventArgs> LinkClickedEvent =
        RoutedEvent.Register<MarkdownTextBlock, MarkdownLinkEventArgs>(nameof(LinkClicked), RoutingStrategies.Bubble);

    private static readonly Cursor Hand = new(StandardCursorType.Hand);

    private readonly List<Link> _links = [];
    private Link? _over;
    private Link? _pressed;

    /// <summary>
    /// Raised when a link is clicked.
    /// </summary>
    public event EventHandler<MarkdownLinkEventArgs>? LinkClicked
    {
        add => AddHandler(LinkClickedEvent, value);
        remove => RemoveHandler(LinkClickedEvent, value);
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(SelectableTextBlock);

    /// <summary>
    /// Makes a part of the text a link.
    /// </summary>
    /// <param name="start">Where it starts, in characters; an image is one.</param>
    /// <param name="length">How long it is.</param>
    /// <param name="target">Where it leads, as it is written in the text.</param>
    public void AddLink(int start, int length, string target) => _links.Add(new Link(start, length, target));

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        // The text gives what is in it all the room it asks for.
        if (double.IsFinite(availableSize.Width) && (Inlines is { } inlines))
        {
            foreach (InlineUIContainer container in inlines.OfType<InlineUIContainer>())
            {
                container.Child.MaxWidth = availableSize.Width;
            }
        }

        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        PointAt(LinkAt(e.GetPosition(this)));
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        PointAt(null);
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _pressed = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed ? LinkAt(e.GetPosition(this)) : null;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        Link? pressed = _pressed;
        _pressed = null;

        // Dragged over, a link is being selected.
        if ((pressed is not null) && (SelectionStart == SelectionEnd) && (e.InitialPressMouseButton == MouseButton.Left) && (LinkAt(e.GetPosition(this)) == pressed))
        {
            RaiseEvent(new MarkdownLinkEventArgs(LinkClickedEvent, pressed.Target));
        }
    }

    // The pointer says that there is a link, and the tip where it goes: what a link reads is not always that.
    private void PointAt(Link? link)
    {
        if (link == _over)
        {
            return;
        }

        _over = link;

        if (link is null)
        {
            ClearValue(CursorProperty);
            ToolTip.SetIsOpen(this, false);
            ClearValue(ToolTip.TipProperty);
        }
        else
        {
            SetCurrentValue(CursorProperty, Hand);
            ToolTip.SetTip(this, new TextBlock { Text = link.Target, TextWrapping = TextWrapping.Wrap, MaxLines = 4 });
        }
    }

    private Link? LinkAt(Point point)
    {
        if (_links.Count == 0)
        {
            return null;
        }

        // The nearest character, then whether the point is really over the link: past the end of a line it is not.
        int position = TextLayout.HitTestPoint(point).TextPosition;

        return _links.Find(link => (position >= link.Start)
            && (position <= (link.Start + link.Length))
            && TextLayout.HitTestTextRange(link.Start, link.Length).Any(area => area.Contains(point)));
    }

    private sealed record Link(int Start, int Length, string Target);
}
