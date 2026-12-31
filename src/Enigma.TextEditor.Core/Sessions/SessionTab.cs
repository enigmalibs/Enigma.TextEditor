namespace Enigma.TextEditor.Core.Sessions;

/// <summary>
/// One tab of a saved session: the buffer it showed, and where it was left in it.
/// </summary>
/// <param name="Document">The index of the buffer in <see cref="SessionState.Documents"/>.</param>
/// <param name="CaretOffset">The caret, as an offset into the text; clamped to the text when restored.</param>
/// <param name="VerticalScrollOffset">How far the view was scrolled down, for a tab with no <paramref name="TopLine"/>.</param>
/// <param name="HorizontalScrollOffset">How far the view was scrolled right.</param>
/// <param name="HexRow">The row selected in the hex view, counted from zero; -1 for none.</param>
/// <param name="TopLine">
/// The line at the top of the view, counted from one; 0 when it is not known, as in a session written before 1.26. With
/// word wrap, how far down a line is depends on the lines above it that were laid out so far: the line's number does not.
/// </param>
/// <param name="TopLineOffset">How far down that line the view began: a wrapped one can be taller than the view.</param>
public sealed record SessionTab(
    int Document,
    int CaretOffset = 0,
    double VerticalScrollOffset = 0,
    double HorizontalScrollOffset = 0,
    int HexRow = -1,
    int TopLine = 0,
    double TopLineOffset = 0);
