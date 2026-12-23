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

/// <summary>Some of a found text, and whether it is what was looked for.</summary>
/// <param name="Latex">Set for a formula, which is drawn unless a word was found in it.</param>
public readonly record struct SnippetPiece(string Text, bool IsFound, string? Latex = null);

/// <summary>Shows found words in the sentence they stand in.</summary>
internal static class SearchSnippet
{
    // Two or three lines on the page.
    private const int Longest = 200;
    private const int MostBefore = 80;

    private const string Cut = "…";

    /// <summary>All of a text, such as a title.</summary>
    public static ImmutableArray<SnippetPiece> Whole(SearchedText text, ImmutableArray<FoundPlace> places) =>
        Pieces(text, new(0, text.Text.Length), places);

    /// <summary>
    /// The sentence with the first of the found words, or the part of the text
    /// with the most different ones. Without any it is the beginning.
    /// </summary>
    public static ImmutableArray<SnippetPiece> Around(SearchedText searched, ImmutableArray<FoundPlace> places)
    {
        var text = searched.Text;
        var (first, last) = Best(places);
        var start = StartBefore(text, first);
        var end = EndAfter(text, start, last);

        // Half a formula could not be drawn.
        foreach (var (formula, _) in Drawn(searched, places))
        {
            if (formula.Start < start && start < formula.End)
                start = formula.Start;
            if (formula.Start < end && end < formula.End)
                end = formula.End;
        }

        var pieces = Pieces(searched, new(start, end), places);
        if (pieces.IsEmpty)
            return pieces;

        if (!BeginsASentence(text, start))
            pieces = pieces.Insert(0, new(Cut, IsFound: false));
        if (!EndsASentence(text, end) && !EndsASentence(text, end - 1))
            pieces = pieces.Add(new(Cut, IsFound: false));
        return pieces;
    }

    // From where to where the words stand closest together.
    private static (int First, int Last) Best(ImmutableArray<FoundPlace> places)
    {
        var best = (First: 0, Last: 0);
        var most = 0;
        for (var i = 0; i < places.Length; i++)
        {
            var words = new HashSet<int>();
            var last = 0;
            for (var j = i; j < places.Length && places[j].Range.End - places[i].Range.Start <= Longest - MostBefore; j++)
            {
                if (words.Add(places[j].Word))
                    last = places[j].Range.End;
            }

            if (words.Count > most)
                (best, most) = ((places[i].Range.Start, last), words.Count);
        }

        // One longer than there is room for is still shown, from its start.
        return most == 0 && !places.IsEmpty ? (places[0].Range.Start, places[0].Range.Start + 1) : best;
    }

    private static int StartBefore(string text, int first)
    {
        var earliest = Math.Max(0, first - MostBefore);
        for (var at = first; at > earliest; at--)
        {
            if (EndsASentence(text, at - 1))
                return SkipSpaces(text, at, first);
        }

        if (earliest == 0)
            return SkipSpaces(text, 0, first);

        var space = text.IndexOfAny([' ', '\n'], earliest, first - earliest);
        return space >= 0 ? SkipSpaces(text, space, first) : NotInsideAPair(text, earliest);
    }

    private static int SkipSpaces(string text, int at, int until)
    {
        while (at < until && char.IsWhiteSpace(text[at]))
            at++;
        return at;
    }

    private static int EndAfter(string text, int start, int last)
    {
        var latest = Math.Min(text.Length, start + Longest);
        for (var at = Math.Max(start, last - 1); at < latest; at++)
        {
            if (EndsASentence(text, at))
                return text[at] == '\n' ? at : at + 1;
        }

        if (latest == text.Length)
            return latest;

        var space = text.LastIndexOfAny([' ', '\n'], latest - 1, latest - Math.Max(start, last));
        return space > last ? space : NotInsideAPair(text, latest);
    }

    // A sign outside the first 65536 of Unicode is two characters.
    private static int NotInsideAPair(string text, int at) =>
        at < text.Length && char.IsLowSurrogate(text[at]) ? at + 1 : at;

    // "Fig. 2" and "et al. found" go on after their full stop, as a small
    // letter or a number shows.
    private static bool EndsASentence(string text, int at)
    {
        if (at >= text.Length || text[at] == '\n')
            return true;
        if (text[at] is not ('.' or '?' or '!') || (at + 1 < text.Length && !char.IsWhiteSpace(text[at + 1])))
            return false;

        var next = SkipSpaces(text, at + 1, text.Length);
        return next == text.Length || !(char.IsLower(text[next]) || char.IsDigit(text[next]) || text[next] == '(');
    }

    private static bool BeginsASentence(string text, int at)
    {
        var before = at - 1;
        while (before >= 0 && text[before] != '\n' && char.IsWhiteSpace(text[before]))
            before--;
        return before < 0 || EndsASentence(text, before);
    }

    // One with a found word in it is shown as typed, with the word lit up.
    private static IEnumerable<SearchedFormula> Drawn(SearchedText text, ImmutableArray<FoundPlace> places) =>
        text.Formulas.Where(formula => !places.Any(place =>
            place.Range.Start < formula.Range.End && formula.Range.Start < place.Range.End));

    private static ImmutableArray<SnippetPiece> Pieces(
        SearchedText searched, TextRange shown, ImmutableArray<FoundPlace> places)
    {
        var text = searched.Text;
        var formulas = Drawn(searched, places)
            .Where(formula => shown.Start <= formula.Range.Start && formula.Range.End <= shown.End).ToList();
        var pieces = ImmutableArray.CreateBuilder<SnippetPiece>();
        var at = shown.Start;
        foreach (var (range, _) in places)
        {
            // Two of the words can share letters.
            var from = Math.Max(range.Start, at);
            var to = Math.Min(range.End, shown.End);
            if (from >= to)
                continue;

            AddBetween(at, from);
            Add(from, to, isFound: true);
            at = to;
        }

        AddBetween(at, shown.End);
        return pieces.ToImmutable();

        void AddBetween(int from, int to)
        {
            foreach (var (range, latex) in formulas.Where(formula => from <= formula.Range.Start && formula.Range.End <= to))
            {
                Add(from, range.Start, isFound: false);
                pieces.Add(new(text[range.Start..range.End], IsFound: false, latex));
                from = range.End;
            }

            Add(from, to, isFound: false);
        }

        void Add(int from, int to, bool isFound)
        {
            if (from >= to)
                return;

            var piece = new SnippetPiece(InOneLine(text[from..to]), isFound);
            if (pieces.Count > 0 && pieces[^1].Latex is null && pieces[^1].IsFound == isFound)
                pieces[^1] = pieces[^1] with { Text = pieces[^1].Text + piece.Text };
            else
                pieces.Add(piece);
        }
    }

    private static string InOneLine(string text)
    {
        var line = new StringBuilder(text.Length);
        foreach (var letter in text)
        {
            var isSpace = char.IsWhiteSpace(letter);
            if (!isSpace || line.Length == 0 || line[^1] != ' ')
                line.Append(isSpace ? ' ' : letter);
        }

        return line.ToString();
    }
}
