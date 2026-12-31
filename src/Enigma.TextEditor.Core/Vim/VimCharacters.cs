using System;

namespace Enigma.TextEditor.Core.Vim;

/// <summary>
/// Steps through text by whole characters, whatever they take in UTF-16.
/// </summary>
/// <remarks>
/// <para>
/// A character outside the basic plane — an emoji, for one — is a surrogate pair: two <see cref="char"/>s that mean
/// nothing apart. Offsets count <see cref="char"/>s, so every command that says "one character" goes through here. Half
/// a pair left in the text is worse than an ugly glyph: no encoding can write it, so the file could not be saved, nor
/// the session kept.
/// </para>
/// <para>
/// A character is a code point, which is vim's own unit: a letter and the combining accent after it are two.
/// </para>
/// </remarks>
internal static class VimCharacters
{
    /// <summary>
    /// Whether an offset falls between the two halves of a character.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset; any value.</param>
    /// <returns>Whether it does.</returns>
    public static bool IsInside(IVimBuffer buffer, int offset)
        => (offset > 0)
            && (offset < buffer.TextLength)
            && char.IsSurrogatePair(buffer.CharAt(offset - 1), buffer.CharAt(offset));

    /// <summary>
    /// Whether an index falls between the two halves of a character.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index; any value.</param>
    /// <returns>Whether it does.</returns>
    public static bool IsInside(ReadOnlySpan<char> text, int index)
        => (index > 0) && (index < text.Length) && char.IsSurrogatePair(text[index - 1], text[index]);

    /// <summary>
    /// Where the character at an offset starts.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset, on either half of the character.</param>
    /// <returns>The offset itself, or the one before it when it falls inside a character.</returns>
    public static int Start(IVimBuffer buffer, int offset) => IsInside(buffer, offset) ? offset - 1 : offset;

    /// <summary>
    /// Where the character after the one at an offset starts.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset, on either half of the character.</param>
    /// <returns>The offset just past the character, never past the end of the buffer.</returns>
    public static int After(IVimBuffer buffer, int offset)
    {
        int next = Math.Min(offset + 1, buffer.TextLength);

        return IsInside(buffer, next) ? next + 1 : next;
    }

    /// <summary>
    /// Where the character before an offset starts.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The offset of that character, never before the start of the buffer.</returns>
    public static int Before(IVimBuffer buffer, int offset) => Start(buffer, Math.Max(offset - 1, 0));

    /// <summary>
    /// Steps a number of characters to the right.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">Where to start.</param>
    /// <param name="count">How many characters.</param>
    /// <param name="limit">The offset not to go past.</param>
    /// <returns>The offset reached.</returns>
    public static int Right(IVimBuffer buffer, int offset, int count, int limit)
    {
        for (int step = 0; (step < count) && (offset < limit); step++)
        {
            offset = After(buffer, offset);
        }

        return Math.Min(offset, limit);
    }

    /// <summary>
    /// Steps a number of characters to the left.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">Where to start.</param>
    /// <param name="count">How many characters.</param>
    /// <param name="limit">The offset not to go before.</param>
    /// <returns>The offset reached.</returns>
    public static int Left(IVimBuffer buffer, int offset, int count, int limit)
    {
        for (int step = 0; (step < count) && (offset > limit); step++)
        {
            offset = Before(buffer, offset);
        }

        return Math.Max(offset, limit);
    }

    /// <summary>
    /// Counts the characters between two offsets.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="start">Where to start.</param>
    /// <param name="end">Where to stop, not before the start.</param>
    /// <returns>How many there are.</returns>
    public static int Count(IVimBuffer buffer, int start, int end)
    {
        int count = 0;

        for (int offset = start; offset < end; offset = After(buffer, offset))
        {
            count++;
        }

        return count;
    }

    /// <summary>
    /// Whether every surrogate of a text has its other half beside it.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether the text is whole.</returns>
    public static bool IsWhole(ReadOnlySpan<char> text)
    {
        for (int index = 0; index < text.Length; index++)
        {
            if (!char.IsSurrogate(text[index]))
            {
                continue;
            }

            index++;

            if (!IsInside(text, index))
            {
                return false;
            }
        }

        return true;
    }
}
