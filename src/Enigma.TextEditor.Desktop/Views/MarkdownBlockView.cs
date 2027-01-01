using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Imaging;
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

    /// <summary>
    /// Defines the <c>ImageFolder</c> attached property: the folder the paths of the images start from, for every block
    /// below the control it is set on.
    /// </summary>
    public static readonly AttachedProperty<string?> ImageFolderProperty =
        AvaloniaProperty.RegisterAttached<MarkdownBlockView, Control, string?>("ImageFolder", inherits: true);

    /// <summary>
    /// Defines the <c>Images</c> attached property: what reads the images, for every block below the control it is set on.
    /// </summary>
    internal static readonly AttachedProperty<MarkdownImages?> ImagesProperty =
        AvaloniaProperty.RegisterAttached<MarkdownBlockView, Control, MarkdownImages?>("Images", inherits: true);

    // A block with more than a page of pictures shows the first ones.
    private const int MaximumImages = 20;

    // The images of the block by their path, as they were last read.
    private readonly Dictionary<string, Bitmap?> _images = [];
    private bool _isStale = true;

    static MarkdownBlockView()
        => AffectsMeasure<MarkdownBlockView>(BlockProperty, CodeFontProperty, ImageFolderProperty, TextElement.FontSizeProperty);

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

    /// <summary>
    /// Gets the folder the paths of the images start from.
    /// </summary>
    /// <param name="control">A control.</param>
    /// <returns>The folder, or <see langword="null"/> for none.</returns>
    public static string? GetImageFolder(Control control) => control.GetValue(ImageFolderProperty);

    /// <summary>
    /// Sets the folder the paths of the images start from.
    /// </summary>
    /// <param name="control">A control.</param>
    /// <param name="value">The folder, or <see langword="null"/> for none.</param>
    public static void SetImageFolder(Control control, string? value) => control.SetValue(ImageFolderProperty, value);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if ((change.Property == BlockProperty)
            || (change.Property == CodeFontProperty)
            || (change.Property == ImageFolderProperty)
            || (change.Property == TextElement.FontSizeProperty))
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

            Dictionary<string, Bitmap?> shown = [];

            Child = Block is { } block
                ? new MarkdownRenderer(TextElement.GetFontSize(this), GetCodeFont(this), url => ImageAt(url, shown)).Render(block)
                : null;

            LoadImages(shown);

            if (hadKeyboard)
            {
                // Posted: what was just built is not laid out yet, and cannot take the keyboard.
                Dispatcher.UIThread.Post(() => TakeKeyboardBack(box), DispatcherPriority.Loaded);
            }
        }

        return base.MeasureOverride(availableSize);
    }

    // What is known of the image now, noted for it to be read: the block is built again if that says otherwise. Only an
    // image beside the text or below it, as it is written: nothing else is looked at without being asked for.
    private Bitmap? ImageAt(string url, Dictionary<string, Bitmap?> shown)
    {
        MarkdownLink link = MarkdownLink.Of(url);

        if (Path.IsPathRooted(link.Target) || (GetImageFolder(this) is not { } folder) || (link.PathFrom(folder) is not { } path))
        {
            return null;
        }

        if (!shown.TryGetValue(path, out Bitmap? image) && (shown.Count < MaximumImages))
        {
            image = _images.GetValueOrDefault(path) ?? GetValue(ImagesProperty)?.Find(path);
            shown.Add(path, image);
        }

        return image;
    }

    private void LoadImages(Dictionary<string, Bitmap?> shown)
    {
        _images.Clear();

        foreach ((string path, Bitmap? image) in shown)
        {
            _images.Add(path, image);

            // It reports no failure: a file that cannot be read is an image that is not shown.
            _ = LoadImageAsync(path, image);
        }
    }

    private async Task LoadImageAsync(string path, Bitmap? shown)
    {
        if (GetValue(ImagesProperty) is not { } images)
        {
            return;
        }

        Bitmap? image = await images.LoadAsync(path);

        // The block may be showing something else by now, which has its own images on their way.
        if ((image != shown) && _images.TryGetValue(path, out Bitmap? current) && (current == shown))
        {
            _images[path] = image;
            _isStale = true;
            InvalidateMeasure();
        }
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
