using System;
using System.Text.RegularExpressions;

namespace Enigma.TextEditor.Core.Vim;

/// <summary>
/// Where <c>/</c>, <c>?</c>, <c>n</c>, <c>N</c>, <c>*</c> and <c>#</c> land.
/// </summary>
/// <remarks>
/// <para>
/// A regular expression, compiled by <see cref="VimPattern"/>, run over the buffer's whole text taken
/// in one call. That is the one place this engine reads more than a line at a time, and it is the
/// right trade for a markdown note: the alternative is walking <see cref="IVimBuffer.CharAt"/> across
/// a document to re-implement what <see cref="Regex"/> already does, and a pattern may span a line
/// break, which no line-at-a-time scan could see.
/// </para>
/// <para>
/// The matches are the expression's own, taken in order from the start of the text and never
/// overlapping — which is how vim reads them too, with its default <c>cpoptions</c>: standing on the
/// first <c>aa</c> of <c>aaaa</c>, a search for <c>aa</c> lands on the third character, not the
/// second. An empty match — <c>^</c>, <c>\b</c>, <c>x*</c> — is stepped over by one character, so a
/// search never stands still.
/// </para>
/// <para>
/// It always wraps here; whether the wrap was allowed is the engine's question, because the answer is
/// an option and a message rather than a different search. So a search that finds nothing ahead of
/// the caret starts again from the other end, and only a pattern that is nowhere in the buffer at all
/// comes back empty-handed.
/// </para>
/// </remarks>
internal static class VimSearch
{
    /// <summary>
    /// Looks for a match in one direction, wrapping round the end of the buffer.
    /// </summary>
    /// <param name="buffer">The buffer to search.</param>
    /// <param name="pattern">What to look for.</param>
    /// <param name="caret">Where the search starts from. The match never begins here on the first pass.</param>
    /// <param name="forward">Whether to search towards the end of the buffer or towards its start.</param>
    /// <param name="count">How many matches along, never less than one.</param>
    /// <returns>The match, or <see langword="null"/> when the pattern is nowhere in the buffer.</returns>
    /// <exception cref="RegexMatchTimeoutException">A match ran past <see cref="VimPattern.Timeout"/>.</exception>
    /// <remarks>
    /// <para>
    /// The caret's own offset is excluded on the first pass and included on the wrapped one, which is
    /// vim's rule and the reason searching for the word you are standing on says "search hit BOTTOM"
    /// and leaves you where you were rather than reporting that it found nothing.
    /// </para>
    /// <para>
    /// A count is worked out by numbering the matches rather than by searching again from each: from the first match past
    /// the caret, the one <paramref name="count"/> along has a number, and past the last it goes on from the first. So the
    /// text is copied once and read at most twice, whatever the count, and no match is kept.
    /// </para>
    /// </remarks>
    public static VimSearchHit? Find(IVimBuffer buffer, Regex pattern, int caret, bool forward, int count = 1)
    {
        string text = buffer.GetText(0, buffer.TextLength);

        // The matches before the one the first step goes to, and all of them; the latest seen on the way.
        int before = 0;
        int total = 0;
        int latest = -1;

        foreach (ValueMatch match in pattern.EnumerateMatches(text))
        {
            int at = match.Index;

            // The second half of a character: '.' matches each of the two, and the first one was this character's.
            if (VimCharacters.IsInside(text, at))
            {
                continue;
            }

            if (forward)
            {
                if (at <= caret)
                {
                    before++;
                }
                else if ((total - before) == (count - 1))
                {
                    return new VimSearchHit(at, false);
                }
            }
            else if (at < caret)
            {
                before++;
            }
            else if (before >= count)
            {
                // Everything on this side of the caret has been seen, and the count stays within it.
                break;
            }

            total++;
            latest = at;
        }

        if (!forward && (count == 1) && (before > 0))
        {
            // The last one before the caret: the loop stopped at the first one past it, or ran out.
            return new VimSearchHit(latest, false);
        }

        if (total == 0)
        {
            return null;
        }

        // Numbered from the first match. Never below zero nor past the last, after going round as often as it takes.
        long wanted = forward ? (long)before + count - 1 : (long)before - count;
        bool wrapped = forward || (wanted < 0);

        if (wrapped)
        {
            wanted = ((wanted % total) + total) % total;
        }

        return new VimSearchHit(OffsetOf(text, pattern, wanted), wrapped);
    }

    // The offset of a match by its number; there is one.
    private static int OffsetOf(string text, Regex pattern, long number)
    {
        foreach (ValueMatch match in pattern.EnumerateMatches(text))
        {
            if (!VimCharacters.IsInside(text, match.Index) && (number-- == 0))
            {
                return match.Index;
            }
        }

        throw new InvalidOperationException("The text or the pattern changed during the search.");
    }

    /// <summary>
    /// Looks for the match a search from <paramref name="caret"/> would land on, with its length —
    /// what <c>incsearch</c> shows as the current match while the pattern is being typed.
    /// </summary>
    /// <param name="buffer">The buffer to search.</param>
    /// <param name="pattern">What to look for.</param>
    /// <param name="caret">Where the search starts from.</param>
    /// <param name="forward">Which way it goes.</param>
    /// <returns>Where the match starts and how long it is, or <see langword="null"/> when there is none.</returns>
    /// <exception cref="RegexMatchTimeoutException">A match ran past <see cref="VimPattern.Timeout"/>.</exception>
    public static (int Offset, int Length)? FindMatch(IVimBuffer buffer, Regex pattern, int caret, bool forward)
    {
        string text = buffer.GetText(0, buffer.TextLength);

        Match? first = null;
        Match? last = null;
        Match? ahead = null;
        Match? behind = null;

        foreach (Match match in pattern.Matches(text))
        {
            if (VimCharacters.IsInside(text, match.Index))
            {
                continue;
            }

            first ??= match;
            last = match;

            if ((match.Index > caret) && (ahead is null))
            {
                ahead = match;
            }

            if (match.Index < caret)
            {
                behind = match;
            }
        }

        Match? found = forward ? ahead ?? first : behind ?? last;

        return found is null ? null : (found.Index, found.Length);
    }

    /// <summary>
    /// The word <c>*</c> and <c>#</c> search for: the keyword under or after the caret, or failing
    /// that the run of punctuation there.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="caret">Where the caret is.</param>
    /// <returns>
    /// Where the word starts and the pattern that finds it, or <see langword="null"/> when the line
    /// has nothing left on it from the caret on.
    /// </returns>
    /// <remarks>
    /// Vim's own two-step rule. A keyword — letters, digits and <c>_</c>, the same class <c>w</c>
    /// stops on — anywhere from the caret to the end of the line is preferred, and taken whole even
    /// when it began before the caret; only a line with no keyword left falls back to the non-blank
    /// run under or after the caret. A keyword is searched for between word boundaries, so <c>*</c>
    /// on <c>the</c> skips <c>there</c>; a run of punctuation is searched for as it stands, escaped,
    /// because a boundary means nothing next to a <c>)</c>.
    /// </remarks>
    public static VimSearchWord? WordUnderCaret(IVimBuffer buffer, int caret)
    {
        VimLine line = buffer.GetLineByOffset(caret);
        string text = line.Text;
        int column = Math.Clamp(caret - line.Offset, 0, text.Length);

        int index = column;

        while ((index < text.Length) && (VimWords.ClassOf(text[index]) != VimWords.CharacterClass.Word))
        {
            index++;
        }

        if (index < text.Length)
        {
            (int start, int end) = Run(text, index, VimWords.CharacterClass.Word);

            return new VimSearchWord(line.Offset + start, $@"\b{Regex.Escape(text[start..end])}\b");
        }

        index = column;

        while ((index < text.Length) && (VimWords.ClassOf(text[index]) == VimWords.CharacterClass.Blank))
        {
            index++;
        }

        if (index >= text.Length)
        {
            return null;
        }

        (int from, int to) = Run(text, index, VimWords.CharacterClass.Punctuation);

        return new VimSearchWord(line.Offset + from, Regex.Escape(text[from..to]));
    }

    /// <summary>
    /// The run of one class the character at <paramref name="index"/> belongs to.
    /// </summary>
    private static (int Start, int End) Run(string text, int index, VimWords.CharacterClass @class)
    {
        int start = index;
        int end = index + 1;

        while ((start > 0) && (VimWords.ClassOf(text[start - 1]) == @class))
        {
            start--;
        }

        while ((end < text.Length) && (VimWords.ClassOf(text[end]) == @class))
        {
            end++;
        }

        return (start, end);
    }
}
