using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// Gives the keyboard back to the application when the window's dialog closes and nothing has it.
/// </summary>
/// <remarks>
/// <para>
/// The dialog host moves the focus itself (since Enigma.Avalonia.Desktop 1.4): into the dialog as it opens — on its default
/// button, or else its first, unless its content takes the keyboard — and back, as it closes, to what had it before.
/// What had it before may be gone by then: the item of a menu that has closed, a control the answer removed. The
/// keyboard would then be nowhere, and the first key typed lost. Here it goes to the page on screen instead.
/// </para>
/// <para>
/// The default button matters: a question whose safe answer is Cancel — a confirmation to throw changes away — declares
/// it, so that an Enter typed too soon cannot answer it the other way.
/// </para>
/// </remarks>
internal sealed class DialogKeyboard
{
    private readonly ContentDialog _host;
    private readonly Action _focusFallback;

    private DialogKeyboard(ContentDialog host, Action focusFallback)
    {
        _host = host;
        _focusFallback = focusFallback;
    }

    /// <summary>
    /// Starts following a dialog host.
    /// </summary>
    /// <param name="host">The window's dialog host.</param>
    /// <param name="focusFallback">
    /// Gives the keyboard to the application when what had it before the dialog has gone — the active
    /// pane's editor.
    /// </param>
    /// <returns>The follower.</returns>
    public static DialogKeyboard Attach(ContentDialog host, Action focusFallback)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(focusFallback);

        DialogKeyboard keyboard = new(host, focusFallback);
        host.PropertyChanged += keyboard.OnHostPropertyChanged;

        return keyboard;
    }

    // Posted: the host hides as it closes, and gives the focus back itself when it can. Only then is it known whether
    // anything has it.
    private void OnHostPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if ((e.Property == ContentDialog.IsOpenProperty) && !e.GetNewValue<bool>())
        {
            Dispatcher.UIThread.Post(FocusWhenNothingHasIt, DispatcherPriority.Background);
        }
    }

    private void FocusWhenNothingHasIt()
    {
        // A dialog opened again in the meantime keeps the keyboard.
        if (_host.IsOpen)
        {
            return;
        }

        TopLevel? window = TopLevel.GetTopLevel(_host);

        if ((window?.FocusManager?.GetFocusedElement() is Visual { IsEffectivelyVisible: true } focused)
            && !ReferenceEquals(focused, window)
            && focused.IsAttachedToVisualTree()
            && !_host.IsVisualAncestorOf(focused))
        {
            return;
        }

        _focusFallback();
    }
}
