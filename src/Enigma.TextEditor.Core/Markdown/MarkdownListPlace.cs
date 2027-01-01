using System;
using System.Globalization;
using Markdig.Syntax;

namespace Enigma.TextEditor.Core.Markdown;

/// <summary>
/// What an item of a Markdown list takes from the list around it, and cannot be read from the item alone.
/// </summary>
/// <param name="Number">The item's number with its full stop or bracket — <c>3.</c> — or <see langword="null"/> in a bullet list.</param>
/// <param name="NumberLength">How many characters the list's longest number has, for the items to line up.</param>
/// <param name="IsLoose">Whether the list's items are set apart, as blank lines between them ask.</param>
/// <param name="IsLast">Whether it is the list's last item.</param>
public readonly record struct MarkdownListPlace(string? Number, int NumberLength, bool IsLoose, bool IsLast)
{
    /// <summary>
    /// The place of an item in its list.
    /// </summary>
    /// <param name="list">The list.</param>
    /// <param name="index">The item, counted from zero.</param>
    /// <returns>Its place.</returns>
    /// <remarks>The first number is the one written; those after it count on from there, whatever is written.</remarks>
    public static MarkdownListPlace Of(ListBlock list, int index)
    {
        ArgumentNullException.ThrowIfNull(list);

        bool isLast = index == (list.Count - 1);

        if (!list.IsOrdered)
        {
            return new MarkdownListPlace(null, 0, list.IsLoose, isLast);
        }

        long first = long.TryParse(list.OrderedStart, NumberStyles.None, CultureInfo.InvariantCulture, out long start) ? start : 1;

        return new MarkdownListPlace(NumberOf(list, first + index), NumberOf(list, first + list.Count - 1).Length, list.IsLoose, isLast);
    }

    private static string NumberOf(ListBlock list, long number)
        => number.ToString(CultureInfo.InvariantCulture) + (list.OrderedDelimiter == ')' ? ')' : '.');
}
