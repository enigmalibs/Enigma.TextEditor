using Avalonia.Controls;
using Enigma.TextEditor.Desktop.ViewModels;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// The bytes of the active document, in the panel on the right: the rows of <see cref="HexPanelViewModel"/>, or what it
/// says in their place.
/// </summary>
public partial class HexPanelView : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HexPanelView"/> class.
    /// </summary>
    public HexPanelView()
    {
        InitializeComponent();

        // For the keyboard to have somewhere to be while there are no rows.
        Focusable = true;
        IsTabStop = false;
    }

    /// <summary>
    /// Gets the rows.
    /// </summary>
    internal HexView HexView => Hex;

    /// <summary>
    /// Gives the keyboard to the rows, or to the view itself when there are none.
    /// </summary>
    internal void FocusContent()
    {
        if (DataContext is HexPanelViewModel { Message: null })
        {
            Hex.FocusRows();
        }
        else
        {
            Focus();
        }
    }
}
