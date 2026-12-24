// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text;

namespace StudyDiary.Domain.Papers;

/// <summary>
/// The LaTeX people write in BibTeX, as plain words: accents such as
/// <c>\"{o}</c> become letters, and braces and styles go. Formulas between
/// dollar signs stay as they are, for the app to draw.
/// </summary>
internal static class LaTeXText
{
    // Unicode's combining marks, which follow the letter they are over.
    private static readonly Dictionary<string, char> Accents = new()
    {
        ["`"] = '\u0300', ["'"] = '\u0301', ["^"] = '\u0302', ["~"] = '\u0303', ["="] = '\u0304',
        ["u"] = '\u0306', ["."] = '\u0307', ["\""] = '\u0308', ["r"] = '\u030A', ["H"] = '\u030B',
        ["v"] = '\u030C', ["d"] = '\u0323', ["c"] = '\u0327', ["k"] = '\u0328', ["b"] = '\u0331',
    };

    private static readonly Dictionary<string, string> Letters = new()
    {
        ["aa"] = "å", ["AA"] = "Å", ["ae"] = "æ", ["AE"] = "Æ", ["oe"] = "œ", ["OE"] = "Œ",
        ["o"] = "ø", ["O"] = "Ø", ["l"] = "ł", ["L"] = "Ł", ["ss"] = "ß", ["i"] = "i", ["j"] = "j",
        ["dh"] = "ð", ["DH"] = "Ð", ["dj"] = "đ", ["DJ"] = "Đ", ["th"] = "þ", ["TH"] = "Þ",
        ["textendash"] = "–", ["textemdash"] = "—", ["textquoteright"] = "’", ["textquoteleft"] = "‘",
        ["textdegree"] = "°", ["textregistered"] = "®", ["texttrademark"] = "™",
        ["ldots"] = "…", ["dots"] = "…",
    };

    // Longest first, since each begins like the next.
    private static readonly (string Typed, string Shown)[] Signs =
        [("---", "—"), ("--", "–"), ("``", "“"), ("''", "”"), ("~", " ")];

    public static string ToPlain(string latex)
    {
        var plain = new StringBuilder();

        for (var at = 0; at < latex.Length;)
        {
            var c = latex[at];
            if (c == '\\')
                at = Command(latex, at + 1, plain);
            else if (c == '$')
                at = Formula(latex, at, plain);
            else if (c is '{' or '}')
                at++;
            else if (Signs.FirstOrDefault(sign => Follows(latex, at, sign.Typed)) is { Typed: not null } sign)
            {
                plain.Append(sign.Shown);
                at += sign.Typed.Length;
            }
            else
            {
                plain.Append(c);
                at++;
            }
        }

        return OnOneLine(plain.ToString()).Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// The parts between a separator, but not where it is inside braces. A space
    /// in the separator is any white space. Empty parts are left out.
    /// </summary>
    public static List<string> SplitOutsideBraces(string text, string separator)
    {
        var spaced = OnOneLine(text);
        var parts = new List<string>();
        var (start, depth) = (0, 0);

        for (var at = 0; at < spaced.Length; at++)
        {
            if (spaced[at] == '\\')
                at++;
            else if (spaced[at] == '{')
                depth++;
            else if (spaced[at] == '}')
                depth--;
            else if (depth == 0
                && string.Compare(spaced, at, separator, 0, separator.Length, StringComparison.OrdinalIgnoreCase) == 0)
            {
                parts.Add(spaced[start..at]);
                start = at + separator.Length;
                // The space that ends one " and " may begin the next.
                at = start - 1;
            }
        }

        parts.Add(spaced[start..]);
        return [.. parts.Select(part => part.Trim()).Where(part => part != "")];
    }

    // What follows a backslash. Returns where reading goes on.
    private static int Command(string latex, int at, StringBuilder plain)
    {
        if (at >= latex.Length)
            return at;

        var end = at + 1;
        if (char.IsAsciiLetter(latex[at]))
        {
            while (end < latex.Length && char.IsAsciiLetter(latex[end]))
                end++;
        }

        var name = latex[at..end];
        if (Accents.TryGetValue(name, out var accent) && LetterAfter(latex, end) is var (letter, next))
        {
            plain.Append(letter).Append(accent);
            return next;
        }

        if (Letters.TryGetValue(name, out var special))
        {
            plain.Append(special);
            return AfterSpace(latex, end);
        }

        // \\ and \, are spaces, and \& and its like the sign itself. Of any other command, such as
        // \emph, only what it is applied to is kept.
        if (!char.IsAsciiLetter(name[0]))
            plain.Append(name is "\\" or "," or ";" or ":" ? " " : name is "/" or "-" ? "" : name);
        else if (at == 1 && end == latex.Length)
            plain.Append(name);

        return end;
    }

    // The letter an accent is for: "o", "{o}", "\i" or "{\i}".
    private static (string Letter, int Next)? LetterAfter(string latex, int at)
    {
        at = AfterSpace(latex, at);
        var isInBraces = at < latex.Length && latex[at] == '{';
        if (isInBraces)
            at++;

        string letter;
        if (at < latex.Length && latex[at] == '\\')
        {
            var plain = new StringBuilder();
            at = Command(latex, at + 1, plain);
            letter = plain.ToString();
        }
        else if (at < latex.Length && char.IsLetter(latex[at]))
            letter = latex[at++].ToString();
        else
            return null;

        return (letter, isInBraces && at < latex.Length && latex[at] == '}' ? at + 1 : at);
    }

    // Kept as typed. Publishers wrap the parts in \ensuremath, which is for
    // text outside a formula and which not every reader of LaTeX knows.
    private static int Formula(string latex, int at, StringBuilder plain)
    {
        var end = latex.IndexOf('$', at + 1);
        if (end < 0)
        {
            plain.Append('$');
            return at + 1;
        }

        plain.Append(latex[at..(end + 1)].Replace("\\ensuremath", ""));
        return end + 1;
    }

    private static int AfterSpace(string latex, int at)
    {
        while (at < latex.Length && latex[at] == ' ')
            at++;

        return at;
    }

    private static bool Follows(string text, int at, string what) =>
        string.CompareOrdinal(text, at, what, 0, what.Length) == 0;

    private static string OnOneLine(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
