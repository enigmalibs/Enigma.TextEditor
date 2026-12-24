using System;

namespace Enigma.TextEditor.Core.Documents;

/// <summary>
/// One replacement that turns a text into another: what is taken out at an offset, and what is put there instead.
/// </summary>
/// <param name="Offset">Where the texts start to differ.</param>
/// <param name="RemovalLength">How many characters of the old text go.</param>
/// <param name="Inserted">What the new text has in their place.</param>
/// <remarks>
/// Replacing only the run that differs, rather than the whole text, is what lets an editor keep its caret, its
/// selection and its scroll position where they are while a file grows.
/// </remarks>
public readonly record struct TextSplice(int Offset, int RemovalLength, string Inserted)
{
    /// <summary>
    /// Gets a value indicating whether the splice changes nothing.
    /// </summary>
    public bool IsEmpty => (RemovalLength == 0) && string.IsNullOrEmpty(Inserted);

    /// <summary>
    /// Finds the smallest single replacement that turns one text into another.
    /// </summary>
    /// <param name="before">The text as it is.</param>
    /// <param name="after">The text as it is to be.</param>
    /// <returns>The run that differs; an empty splice when the texts are the same.</returns>
    /// <exception cref="ArgumentNullException">Either argument is <see langword="null"/>.</exception>
    /// <remarks>
    /// What the texts share at their start is taken first, then what they share at their end: a line added after an
    /// identical one is an insertion at the end, not one before it.
    /// </remarks>
    public static TextSplice Between(string before, string after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);

        int prefix = before.AsSpan().CommonPrefixLength(after);
        int suffix = CommonSuffixLength(before.AsSpan(prefix), after.AsSpan(prefix));

        return new TextSplice(
            prefix,
            before.Length - prefix - suffix,
            after.Substring(prefix, after.Length - prefix - suffix));
    }

    private static int CommonSuffixLength(ReadOnlySpan<char> before, ReadOnlySpan<char> after)
    {
        int limit = Math.Min(before.Length, after.Length);
        int length = 0;

        while ((length < limit) && (before[^(length + 1)] == after[^(length + 1)]))
        {
            length++;
        }

        return length;
    }
}
