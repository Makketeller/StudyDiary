// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Text.RegularExpressions;
using RaTeX;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Reads LaTeX, chemistry included, and says where each of its signs goes. The
/// engine is RaTeX, a library outside .NET, so whatever goes wrong with it is
/// caught here: a formula that cannot be drawn must not cost anyone an entry.
/// </summary>
public static partial class FormulaReader
{
    // "parse error: ParseError at position 7: " in front of what is wrong.
    [GeneratedRegex(@"^(parse error: )?(ParseError( at position \d+)?: )?")]
    private static partial Regex BeforeTheReason();

    // RaTeX 1.0.0 leaves out the last row of a matrix, whatever is in it, when
    // the row's last place is empty. An empty group there keeps the row.
    [GeneratedRegex(@"(?<!\\)&(?=\s*\\end\{)")]
    private static partial Regex EmptyLastPlace();

    /// <param name="isOnItsOwn">False for one within a line, which is set smaller.</param>
    /// <param name="measured">
    /// The size of letters the formula fonts lack, once a font for them is found.
    /// </param>
    public static FormulaReading Read(
        string latex, bool isOnItsOwn, ReadOnlySpan<FallbackGlyphMetrics> measured = default)
    {
        ArgumentNullException.ThrowIfNull(latex);

        var options = new RatexOptions { Mode = isOnItsOwn ? RatexMode.Display : RatexMode.Inline };
        try
        {
            latex = EmptyLastPlace().Replace(latex, "&{}");
            return Ratex.TryParseAndLayoutWithFallbackMetrics(latex, measured, options, out var layout, out var error)
                ? new(layout, null)
                : new(null, BeforeTheReason().Replace(error.NativeMessage ?? "", ""));
        }
        catch (Exception e) when (e is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            return new(null, "The part of StudyDiary that draws formulas did not start on this computer.");
        }
        catch (Exception e) when (e is ArgumentException or RatexProtocolException)
        {
            return new(null, e.Message);
        }
    }
}

/// <summary>One of the two is there: the formula laid out, or why it cannot be.</summary>
public sealed record FormulaReading(DisplayList? Layout, string? Problem);
