// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace StudyDiary.App.ViewModels;

/// <summary>A formula in a text: where it is as typed, and its LaTeX.</summary>
public readonly record struct SearchedFormula(TextRange Range, string Latex);

/// <summary>
/// A text made ready to be searched. Beside it stands the same text without
/// what a search looks past: capitals, accents and the kinds of dash and
/// quotation mark. Both are as long, so a place in one is a place in the other.
/// </summary>
public sealed class SearchedText
{
    public SearchedText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        Text = text;
        Folded = Fold(text);
    }

    /// <summary>A text with formulas in it, which are searched as they were typed.</summary>
    public SearchedText(ImmutableArray<TextPiece> pieces)
        : this(string.Concat(pieces.Select(piece => piece.Text)))
    {
        var formulas = ImmutableArray.CreateBuilder<SearchedFormula>();
        var at = 0;
        foreach (var piece in pieces)
        {
            if (piece.Latex is not null)
                formulas.Add(new(new(at, at + piece.Text.Length), piece.Latex));
            at += piece.Text.Length;
        }

        Formulas = formulas.ToImmutable();
    }

    public string Text { get; }

    /// <summary>Where its formulas are, in order.</summary>
    public ImmutableArray<SearchedFormula> Formulas { get; } = [];

    public string Folded { get; }

    public static string Fold(string text) => string.Create(text.Length, text, (folded, from) =>
    {
        for (var i = 0; i < from.Length; i++)
            folded[i] = Fold(from[i]);
    });

    private static char Fold(char letter) => letter switch
    {
        >= 'A' and <= 'Z' => (char)(letter | 0x20),
        >= '!' and <= '~' => letter,
        _ when char.IsWhiteSpace(letter) => ' ',
        '\u2010' or '\u2011' or '\u2012' or '\u2013' or '\u2014' or '\u2212' => '-',
        '\u2018' or '\u2019' => '\'',
        '\u201C' or '\u201D' or '\u201E' => '"',
        'ø' or 'Ø' => 'o',
        'ł' or 'Ł' => 'l',
        _ when char.IsLetter(letter) => char.ToLowerInvariant(WithoutAccent(letter)),
        _ => letter,
    };

    // "é" comes apart into "e" and its accent, and the micro sign into the
    // Greek letter it looks like. What comes apart into several letters stays.
    // On Linux a library of the system's does this; a letter it gives nothing for
    // stays too.
    private static char WithoutAccent(char letter)
    {
        var parts = letter.ToString().Normalize(NormalizationForm.FormKD);
        return parts is [var plain, .. var marks]
            && marks.All(mark => CharUnicodeInfo.GetUnicodeCategory(mark) == UnicodeCategory.NonSpacingMark)
            ? plain
            : letter;
    }
}
