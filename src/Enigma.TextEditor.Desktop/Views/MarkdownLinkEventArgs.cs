using Avalonia.Interactivity;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// A link of the Markdown preview that was clicked.
/// </summary>
/// <param name="routedEvent">The event.</param>
/// <param name="target">Where the link leads.</param>
internal sealed class MarkdownLinkEventArgs(RoutedEvent routedEvent, string target) : RoutedEventArgs(routedEvent)
{
    /// <summary>
    /// Gets where the link leads, as it is written in the text.
    /// </summary>
    public string Target { get; } = target;
}
