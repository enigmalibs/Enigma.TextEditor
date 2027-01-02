namespace Enigma.TextEditor.Core.Settings;

/// <summary>
/// How the navigation bar draws its entries.
/// </summary>
/// <remarks>
/// Persisted by name, so the numeric values may be reordered but the member names may not.
/// </remarks>
public enum NavigationBarDisplay
{
    /// <summary>
    /// A small icon, with the title as its tooltip.
    /// </summary>
    SmallIcon = 0,

    /// <summary>
    /// A small icon, with the title beside it.
    /// </summary>
    SmallIconAndTitle = 1,

    /// <summary>
    /// A large icon, with the title as its tooltip.
    /// </summary>
    LargeIcon = 2,

    /// <summary>
    /// A large icon, with the title below it.
    /// </summary>
    LargeIconAndTitle = 3,
}
