using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Media;

namespace Enigma.TextEditor.Desktop.Services;

/// <summary>
/// The monospace font families this machine has: the faces the editor's text may be drawn in.
/// </summary>
/// <remarks>
/// <para>
/// Enigma.GitClient's diff-font probe. A face is monospace when a narrow letter and a wide one measure
/// the same: Vim's column motions, block selections and the hex rows all assume every character is as
/// wide as the next.
/// </para>
/// <para>
/// A name is never taken on trust. On Linux the font system answers a family it does not have with the nearest one it
/// has — for <c>Cascadia Mono</c>, often a proportional face — and Avalonia takes that answer, so a list of names stops
/// at its first one whether the machine has it or not. Only names that turn out monospace go into a family built here.
/// </para>
/// <para>
/// Measuring needs a font manager, so nothing here runs before there is an Avalonia platform to ask;
/// callers build their list on first use rather than in a constructor. Any thread can measure.
/// </para>
/// </remarks>
public static class MonospaceFonts
{
    // The platform's own choice: what a Linux desktop is configured to use, and the end of every list here.
    private const string Generic = "monospace";

    private const double ProbeSize = 16;

    // The faces the editor would rather be drawn in, best first; between them, every platform has one.
    private static readonly string[] Preferred = ["Cascadia Mono", "Consolas", "JetBrains Mono", "DejaVu Sans Mono", "Menlo", "Courier New"];

    /// <summary>
    /// Gets the built-in family: the first of the faces the editor prefers that this machine has, and the platform's own
    /// monospace face behind it. Measured on first use, then kept.
    /// </summary>
    public static FontFamily BuiltIn => field ??= FamilyOf(FindBuiltIn());

    /// <summary>
    /// The family for a face the user chose, with the built-in one behind it.
    /// </summary>
    /// <param name="name">The face's name.</param>
    /// <returns>
    /// The two as one family; the built-in one alone when this machine does not have the face — a settings file carried
    /// over from another one — so that the text is still drawn in a monospace face.
    /// </returns>
    public static FontFamily WithFallback(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        string chosen = name.Trim();

        // A substitute will do when it is monospace: the text lines up, and the name may be another one of that very face.
        return IsInstalled(chosen) || HasMonospace(chosen) ? FamilyOf(BuiltIn.FamilyNames.Prepend(chosen)) : BuiltIn;
    }

    /// <summary>
    /// Tells whether a family is monospace.
    /// </summary>
    /// <param name="family">The family.</param>
    /// <returns>
    /// Whether its <c>i</c> and its <c>W</c> are the same width; <see langword="false"/> for a family the
    /// font manager lists but cannot draw.
    /// </returns>
    public static bool IsMonospace(FontFamily family)
    {
        ArgumentNullException.ThrowIfNull(family);

        if (!TryMeasure("i", family, out double narrow) || !TryMeasure("W", family, out double wide))
        {
            return false;
        }

        return (narrow > 0) && (Math.Abs(narrow - wide) < 0.01);
    }

    /// <summary>
    /// Lists the monospace families installed on this machine, by name.
    /// </summary>
    /// <returns>Their names in alphabetical order; empty on a machine with no monospace face at all.</returns>
    public static IReadOnlyList<string> InstalledNames()
        => [.. FontManager.Current.SystemFonts
            .Where(IsMonospace)
            .Select(family => family.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCulture)];

    private static IEnumerable<string> FindBuiltIn()
    {
        string[] preferred = [.. Preferred.Where(HasMonospace)];

        // Neither one of them nor a generic face that keeps its word: whichever monospace face there is.
        return (preferred.Length > 0) || HasMonospace(Generic) ? preferred : InstalledNames().Take(1);
    }

    private static bool HasMonospace(string name) => IsMonospace(new FontFamily(name));

    // By what the face that comes back calls itself. Not by looking in SystemFonts: a name that was asked for once is
    // listed there from then on, whichever face answered to it.
    private static bool IsInstalled(string name)
        => FontManager.Current.TryGetGlyphTypeface(new Typeface(new FontFamily(name)), out GlyphTypeface? face)
            && face.FamilyNames.Values.Append(face.FamilyName).Append(face.TypographicFamilyName).Contains(name, StringComparer.OrdinalIgnoreCase);

    private static FontFamily FamilyOf(IEnumerable<string> names)
        => new(string.Join(", ", names.Append(Generic).Distinct(StringComparer.OrdinalIgnoreCase)));

    // The system collection lists families it cannot always turn into glyphs — a name the platform
    // enumerates but whose file is missing or unreadable — and asking one of those for a typeface throws.
    // A font list is not worth taking the preferences down for.
    private static bool TryMeasure(string text, FontFamily family, out double width)
    {
        try
        {
            width = new FormattedText(
                text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface(family),
                ProbeSize,
                Brushes.Black).Width;

            return true;
        }
        catch (InvalidOperationException)
        {
            width = 0;
            return false;
        }
    }
}
