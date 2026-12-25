// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The letters that TeX's own fonts have at numbers where other fonts have
/// none: "ff" and "fi" set as one, and the Greek of formulas. When a PDF does
/// not name them the engine gives only their number, and "defined" would lose
/// two of its letters.
/// </summary>
internal static partial class TexLetters
{
    // Each at its number, from 0. A dot where there is an accent, which is
    // left out: the letter under it is there by itself, an i or a j without
    // its dot. They are read as "i" and "j".
    private const string InText = "ΓΔΘΛΞΠΣΥΦΨΩ\uFB00\uFB01\uFB02\uFB03\uFB04ij.......ßæœøÆŒØ";
    private const string InFormulas = "ΓΔΘΛΞΠΣΥΦΨΩαβγδϵζηθικλμνξπρστυϕχψωεϑϖϱςφ";

    // The signs of formulas that the engine knows no name of: a prime, an h with
    // a bar, and the sign of a root in its sizes.
    private static readonly string InSigns = new string('.', '0') + "′";
    private static readonly string InMoreSigns = new string('.', '}') + "ℏℏ";
    private static readonly string InLargeSigns = new string('.', 'p') + "√√√√√";

    // Fonts with more letters, for more languages, have these five elsewhere.
    private const char FirstJoined = '\u000B', FirstJoinedInNewer = '\u001B';
    private const char LineEnd = '\r';
    private const int AHandful = 5;
    private const string Joined = "\uFB00\uFB01\uFB02\uFB03\uFB04";

    [GeneratedRegex(@"(\A|\+)CM(R|BX|B|TI|SL|BXTI|BXSL|SS|SSBX|SSI)\d")]
    private static partial Regex TextFont();

    [GeneratedRegex(@"(\A|\+)CMMIB?\d")]
    private static partial Regex FormulaFont();

    [GeneratedRegex(@"(\A|\+)(CMB?SY|MSBM|CMEX)\d")]
    private static partial Regex SignFont();

    /// <summary>All the letters of the font with this name, or null for one that is not known.</summary>
    public static string? Of(string font) =>
        TextFont().IsMatch(font) ? InText : FormulaFont().IsMatch(font) ? InFormulas
        : SignFont().Match(font) is not { Success: true } signs ? null
        : signs.Groups[2].Value switch { "MSBM" => InMoreSigns, "CMEX" => InLargeSigns, _ => InSigns };

    /// <summary>What one of these fonts has at a number, or the number as it was.</summary>
    public static char Read(string? letters, char number) =>
        letters is not null && number < letters.Length && letters[number] != '.' ? letters[number] : number;

    /// <summary>
    /// The same letters with the joined ones of fonts without a name, as old
    /// papers have. Only within a word: elsewhere the number can be any sign.
    /// </summary>
    public static ImmutableArray<PageLetter> PutIn(ImmutableArray<PageLetter> letters)
    {
        var inWords = Enumerable.Range(0, letters.Length).Where(at => IsInAWord(letters, at)).ToList();
        if (inWords.Count == 0)
            return letters;

        // Some papers have their "c" at the number of "fl", which is never the
        // more common of the two.
        var atLineEnd = inWords.Count(at => letters[at].Character == LineEnd);
        var isC = atLineEnd > AHandful && atLineEnd > letters.Count(letter => letter.Character == 'c');
        var isNewer = !inWords.Exists(at =>
            letters[at].Character != LineEnd && IsJoined(letters[at].Character, FirstJoined));

        var read = letters.ToBuilder();
        foreach (var at in inWords)
        {
            var number = letters[at].Character;
            read[at] = letters[at] with
            {
                Character = number == LineEnd ? ReadLineEnd(letters, at, isC)
                    : isNewer && IsJoined(number, FirstJoinedInNewer) ? Joined[number - FirstJoinedInNewer]
                    : Read(InText, number),
            };
        }

        return read.ToImmutable();
    }

    // "fl" ends no word, and its number is also that of a line's end, which
    // the labels of some figures have.
    private static char ReadLineEnd(ImmutableArray<PageLetter> letters, int at, bool isC) =>
        isC ? 'c'
        : at + 1 < letters.Length && Touches(letters[at], letters[at + 1]) ? Read(InText, LineEnd)
        : LineEnd;

    private static bool IsJoined(char number, char first) => number >= first && number < first + Joined.Length;

    private static bool IsInAWord(ImmutableArray<PageLetter> letters, int at) =>
        letters[at] is { Character: >= FirstJoined and < ' ', HasPlace: true, IsMath: false } letter
        && ((at > 0 && Touches(letters[at - 1], letter)) || (at + 1 < letters.Length && Touches(letter, letters[at + 1])));

    // The engine puts a space between words, so this need not be strict. Boxes
    // of fonts without a name can be as low as the letters themselves.
    private static bool Touches(PageLetter left, PageLetter right)
    {
        var height = Math.Max(left.Box.Height, right.Box.Height);
        return (char.IsAsciiLetterLower(left.Character) || char.IsAsciiLetterLower(right.Character))
            && left.HasPlace && right.HasPlace
            && Math.Abs(left.Baseline - right.Baseline) < 0.1 * height
            && Math.Abs(right.Box.Left - left.Box.Right) < 0.3 * height;
    }
}
