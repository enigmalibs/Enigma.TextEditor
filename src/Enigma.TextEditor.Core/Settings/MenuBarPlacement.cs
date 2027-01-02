namespace Enigma.TextEditor.Core.Settings;

/// <summary>
/// Where the window shows its menu bar.
/// </summary>
/// <remarks>
/// Persisted by name, so the numeric values may be reordered but the member names may not.
/// </remarks>
public enum MenuBarPlacement
{
    /// <summary>
    /// In a row of its own, below the title bar.
    /// </summary>
    BelowTitleBar = 0,

    /// <summary>
    /// In the title bar, after the title.
    /// </summary>
    InTitleBar = 1,
}
