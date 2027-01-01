using Avalonia.Controls;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// The Markdown preview: the blocks of <see cref="ViewModels.MarkdownPreviewViewModel"/>, or what it says in their place.
/// </summary>
public partial class MarkdownPreviewView : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownPreviewView"/> class.
    /// </summary>
    public MarkdownPreviewView() => InitializeComponent();
}
