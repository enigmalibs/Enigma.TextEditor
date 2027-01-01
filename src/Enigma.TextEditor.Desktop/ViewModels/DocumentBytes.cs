namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// The bytes of a document.
/// </summary>
/// <param name="Bytes">The bytes; none when there is a <paramref name="Problem"/>.</param>
/// <param name="IsOnDisk">Whether they are what the file holds, rather than what a save would write.</param>
/// <param name="Problem">Why there are none, ready to be shown, or <see langword="null"/>.</param>
public sealed record DocumentBytes(byte[] Bytes, bool IsOnDisk, string? Problem = null);
