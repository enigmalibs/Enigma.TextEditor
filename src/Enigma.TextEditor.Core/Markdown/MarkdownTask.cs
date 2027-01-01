using System;

namespace Enigma.TextEditor.Core.Markdown;

/// <summary>
/// The marker of a task in a Markdown list: <c>[ ]</c> to do, <c>[x]</c> done.
/// </summary>
public static class MarkdownTask
{
    /// <summary>
    /// How many characters a marker has.
    /// </summary>
    public const int Length = 3;

    /// <summary>
    /// Where in the marker the character is that says whether the task is done.
    /// </summary>
    public const int MarkIndex = 1;

    /// <summary>
    /// Reads a marker.
    /// </summary>
    /// <param name="marker">The characters where one is expected.</param>
    /// <returns>Whether the task is done, or <see langword="null"/> when they are not a marker.</returns>
    public static bool? IsDone(ReadOnlySpan<char> marker)
        => marker switch
        {
            "[ ]" => false,
            "[x]" or "[X]" => true,
            _ => null,
        };

    /// <summary>
    /// The character that says whether a task is done.
    /// </summary>
    /// <param name="isDone">Whether it is.</param>
    /// <returns>An <c>x</c> or a space.</returns>
    public static char MarkOf(bool isDone) => isDone ? 'x' : ' ';
}
