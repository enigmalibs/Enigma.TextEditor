using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Core.Markdown;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// One block of the Markdown preview: it builds the block's controls, and builds them again when it is given another
/// block, as the list does on scrolling, or the font changes.
/// </summary>
public sealed class MarkdownBlockView : Decorator
{
    /// <summary>
    /// Defines the <see cref="Block"/> property.
    /// </summary>
    public static readonly StyledProperty<MarkdownBlock?> BlockProperty =
        AvaloniaProperty.Register<MarkdownBlockView, MarkdownBlock?>(nameof(Block));

    /// <summary>
    /// Defines the <c>CodeFont</c> attached property: the font code is set in, for every block below the control it is
    /// set on.
    /// </summary>
    public static readonly AttachedProperty<FontFamily> CodeFontProperty =
        AvaloniaProperty.RegisterAttached<MarkdownBlockView, Control, FontFamily>("CodeFont", FontFamily.Default, inherits: true);

    private bool _isStale = true;

    static MarkdownBlockView()
        => AffectsMeasure<MarkdownBlockView>(BlockProperty, CodeFontProperty, TextElement.FontSizeProperty);

    /// <summary>
    /// Gets or sets the block shown.
    /// </summary>
    public MarkdownBlock? Block
    {
        get => GetValue(BlockProperty);
        set => SetValue(BlockProperty, value);
    }

    /// <summary>
    /// Gets the font code is set in.
    /// </summary>
    /// <param name="control">A control.</param>
    /// <returns>The font.</returns>
    public static FontFamily GetCodeFont(Control control) => control.GetValue(CodeFontProperty);

    /// <summary>
    /// Sets the font code is set in.
    /// </summary>
    /// <param name="control">A control.</param>
    /// <param name="value">The font.</param>
    public static void SetCodeFont(Control control, FontFamily value) => control.SetValue(CodeFontProperty, value);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if ((change.Property == BlockProperty) || (change.Property == CodeFontProperty) || (change.Property == TextElement.FontSizeProperty))
        {
            _isStale = true;
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Built here rather than as the properties change: the font reaches the block after the block itself does, and it
    /// would be built twice.
    /// </remarks>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (_isStale)
        {
            _isStale = false;
            bool hadKeyboard = IsKeyboardFocusWithin;
            int box = hadKeyboard ? Array.FindIndex(Boxes(), candidate => candidate.IsFocused) : -1;

            Child = Block is { } block
                ? new MarkdownRenderer(TextElement.GetFontSize(this), GetCodeFont(this)).Render(block)
                : null;

            if (hadKeyboard)
            {
                // Posted: what was just built is not laid out yet, and cannot take the keyboard.
                Dispatcher.UIThread.Post(() => TakeKeyboardBack(box), DispatcherPriority.Loaded);
            }
        }

        return base.MeasureOverride(availableSize);
    }

    private MarkdownTaskBox[] Boxes() => [.. this.GetVisualDescendants().OfType<MarkdownTaskBox>()];

    // What had the keyboard is gone with the controls it was among: the same checkbox takes it, or else the preview,
    // rather than nothing. Not when it has gone somewhere else meanwhile.
    private void TakeKeyboardBack(int box)
    {
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Visual { IsEffectivelyVisible: true } focused
            && (focused is not TopLevel))
        {
            return;
        }

        MarkdownTaskBox[] boxes = Boxes();

        if ((box >= 0) && (box < boxes.Length))
        {
            boxes[box].Focus();
        }
        else
        {
            this.FindAncestorOfType<ScrollViewer>()?.Focus();
        }
    }
}
