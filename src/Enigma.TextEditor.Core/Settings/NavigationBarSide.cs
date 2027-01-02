namespace Enigma.TextEditor.Core.Settings;

/// <summary>
/// The side of the window its navigation bar is on.
/// </summary>
/// <remarks>
/// Persisted by name, so the numeric values may be reordered but the member names may not.
/// </remarks>
public enum NavigationBarSide
{
    /// <summary>
    /// On the left of the page.
    /// </summary>
    Left = 0,

    /// <summary>
    /// On the right of the page.
    /// </summary>
    Right = 1,

    /// <summary>
    /// Above the page, under the menu bar.
    /// </summary>
    Top = 2,

    /// <summary>
    /// Below the page, above the status bar.
    /// </summary>
    Bottom = 3,
}
