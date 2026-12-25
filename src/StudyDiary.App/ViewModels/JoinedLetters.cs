// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Text;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The letters that a font sets as one, such as "ff" and "fi", in a PDF that
/// a browser wrote. Firefox's "Save to PDF" gives them other signs, mostly from
/// the part of Unicode that means nothing by itself, numbered anew in each font.
/// They are drawn right and cannot be read, so "defined" would be "dened". Which
/// sign is which shows in the words it stands in.
/// </summary>
internal static class JoinedLetters
{
    private const char FirstPrivate = '\uE000', LastPrivate = '\uF8FF';

    // What stands at the numbers that PostScript's fonts have "fi" and "fl" at.
    private const char AtFi = '\u00AE', AtFl = '\u00AF';

    // Parts of words that have the letters in them, common enough that a page
    // with a few such words has one. English, as most papers are. The more
    // common letters come first, for a part that could be either. A part has two
    // letters more at least, or a formula's "Δt" would be "fit".
    private static readonly ImmutableArray<(char Letter, string Spelled, ImmutableArray<string> Parts)> All =
    [
        ('\uFB00', "ff", Words(
            "affect afford buff cliff coff cutoff differ diffract diffus effect effort falloff offer offset offs "
            + "off onoff payoff pfeiff puff scaff schrieff sheff staff stiff stuff suffer tariff tradeoff")),
        ('\uFB01', "fi", Words(
            "artific benefi confi defici defin edifi fiber fibr fiction fidel field fierc fifteen fifth fifty fight figur "
            + "file fill film filt final finan find fine finger finish finit fire firm first fiscal fish fission fits fitt five fixe fixi "
            + "ific ified ifies infin modifi prefix profil sacrific satisfi scientific simplifi specifi suffix unifi verifi")),
        ('\uFB02', "fl", Words(
            "conflat conflict deflat deflect flag flame flash flat flav flaw flaws fledg flee flex flick flight flip float "
            + "flood floor flop flow fluc fluct fluen fluid fluor flux fly inflam inflat inflect inflow influ outflow "
            + "reflect reflex superfl briefl")),
        ('\uFB03', "ffi", Words(
            "affili affin affirm coeffici diffic diffid effici graffi griffi muffin offic paraffin pfaffi raffi sheffie suffic suffix traffic")),
        ('\uFB04', "ffl", Words(
            "affluen baffl effluen muffl offline raffl shuffl souffl waffl")),
    ];

    private static ImmutableArray<string> Words(string words) => [.. words.Split(' ')];

    /// <summary>Whether a sign can be such letters, by the font it is from.</summary>
    public static bool CanBe(char character) =>
        character is (>= FirstPrivate and <= LastPrivate) or AtFi or AtFl;

    /// <summary>
    /// The same letters with the joined ones in place of such signs. One that
    /// makes no word stays as it was.
    /// </summary>
    public static ImmutableArray<PageLetter> PutIn(ImmutableArray<PageLetter> letters)
    {
        var inWords = Enumerable.Range(0, letters.Length).Where(at => CanBe(letters[at].Character) && IsInAWord(letters, at)).ToList();
        if (inWords.Count == 0)
            return letters;

        var read = letters.ToBuilder();
        // One sign is the same letters all over the page, so the words that are
        // known tell the others too.
        foreach (var places in inWords.GroupBy(at => (letters[at].Font, letters[at].Character)))
        {
            if (Tell(places.Key.Character, [.. places.Select(at => WordAround(letters, at))]) is not { } letter)
                continue;

            foreach (var at in places)
                read[at] = letters[at] with { Character = letter };
        }

        return read.ToImmutable();
    }

    // The more letters around it fit, the less they do so by chance: "difficult"
    // without its "i" still has "diff" in it.
    private static char? Tell(char sign, ImmutableArray<(string Before, string After)> words)
    {
        var best = All
            .Where(joined => sign >= FirstPrivate || joined.Letter == (sign == AtFi ? '\uFB01' : '\uFB02'))
            .Select(joined => (joined.Letter, Fit: words.Sum(word => LettersThatFit(joined.Spelled, joined.Parts, word))))
            .MaxBy(joined => joined.Fit);
        return best.Fit > 0 ? best.Letter : null;
    }

    private static int LettersThatFit(string spelled, ImmutableArray<string> parts, (string Before, string After) around)
    {
        var word = around.Before + spelled + around.After;
        return parts.Where(part => IsAround(part)).Select(part => part.Length - spelled.Length).DefaultIfEmpty().Max();

        // With the joined letters in it, and not beside them.
        bool IsAround(string part)
        {
            var from = Math.Max(0, around.Before.Length + spelled.Length - part.Length);
            var at = word.IndexOf(part, from, StringComparison.OrdinalIgnoreCase);
            return at >= 0 && at <= around.Before.Length;
        }
    }

    // The two signs that have a meaning of their own can end a word with it, as
    // a trade mark does, where "fi" and "fl" end none.
    private static bool IsInAWord(ImmutableArray<PageLetter> letters, int at)
    {
        var (before, after) = WordAround(letters, at);
        return after is [>= 'a' and <= 'z', ..] || (before.Length > 0 && letters[at].Character >= FirstPrivate);
    }

    // Over the end of a line too, where the word is broken.
    private static (string Before, string After) WordAround(ImmutableArray<PageLetter> letters, int at)
    {
        var (before, after) = (new StringBuilder(), new StringBuilder());
        for (var i = at - 1; i >= 0 && GoesOn(letters[i]); i--)
            Add(before, letters[i], first: true);
        for (var i = at + 1; i < letters.Length && GoesOn(letters[i]); i++)
            Add(after, letters[i], first: false);

        return (before.ToString(), after.ToString());

        static bool GoesOn(PageLetter letter) => letter.BreaksWord || char.IsAsciiLetter(letter.Character);

        static void Add(StringBuilder word, PageLetter letter, bool first)
        {
            if (!letter.BreaksWord)
                word.Insert(first ? 0 : word.Length, letter.Character);
        }
    }
}
