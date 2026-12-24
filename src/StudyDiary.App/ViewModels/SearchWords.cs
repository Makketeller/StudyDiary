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
/// What is looked for, and the rules for finding it (DESIGN §4): every word
/// must be somewhere, words in quotation marks belong together, and a word
/// spelled almost the same counts where the word itself is not.
/// </summary>
public sealed partial class SearchWords
{
    // A page can have a letter thousands of times, and nobody is shown more.
    private const int MostPlaces = 50;

    // Up to this long, words that differ by one letter are mostly other words:
    // "band" and "bond".
    private const int LongestSpelledExactly = 4;
    private const int LongestWithOneSlip = 8;
    private const int LongestWord = 40;

    private readonly ImmutableArray<Word> _words;
    private readonly bool _mayBeUnfinished;

    private SearchWords(ImmutableArray<Word> words, bool mayBeUnfinished = false)
    {
        _words = words;
        _mayBeUnfinished = mayBeUnfinished;
    }

    /// <param name="Slips">How many letters may be wrong, missing, too many or swapped.</param>
    private sealed record Word(string Text, int Slips);

    [GeneratedRegex("\"(?<phrase>[^\"]*)\"?|(?<word>[^ \"]+)")]
    private static partial Regex Part();

    public static SearchWords Read(string typed)
    {
        ArgumentNullException.ThrowIfNull(typed);

        var words = Part().Matches(SearchedText.Fold(typed))
            .Select(part => part.Groups["word"] is { Success: true } word
                ? Alone(word.Value.Trim(',', ';'))
                : new Word(string.Join(' ', part.Groups["phrase"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)), 0))
            .Where(word => word.Text.Length > 0)
            .DistinctBy(word => word.Text);
        return new([.. words]);
    }

    // A slip is forgiven in words, and not in numbers, formulas or tags.
    private static Word Alone(string text) => new(text,
        text.Length is <= LongestSpelledExactly or > LongestWord || !text.All(letter => char.IsLetter(letter) || letter == '-') ? 0
        : text.Length <= LongestWithOneSlip ? 1
        : 2);

    public bool IsEmpty => _words.IsEmpty;

    /// <summary>
    /// The same words, where one with a slip in it may also be the beginning of
    /// a longer word, as it is while someone types. That fits many more words,
    /// so it is for when nothing else was found.
    /// </summary>
    public SearchWords AsUnfinished() => new(_words, mayBeUnfinished: true);

    /// <summary>
    /// Finds the words in texts that belong together, such as a title and a
    /// body. Null unless each word is in one of them.
    /// </summary>
    /// <param name="tags">A word with a # in front may instead begin one of these.</param>
    public SearchMatch? Find(IReadOnlyList<SearchedText> texts, IReadOnlyList<string>? tags = null)
    {
        ArgumentNullException.ThrowIfNull(texts);

        var nearness = Nearness.Word;
        var places = new List<FoundPlace>?[texts.Count];
        for (var i = 0; i < _words.Length; i++)
        {
            if (tags is not null && BeginsATag(_words[i], tags))
                continue;
            if (Find(_words[i], texts) is not { } found)
                return null;

            nearness = (Nearness)Math.Max((int)nearness, (int)found.Nearness);
            for (var text = 0; text < texts.Count; text++)
            {
                if (found.Places[text] is { } ranges)
                    (places[text] ??= []).AddRange(ranges.Select(range => new FoundPlace(range, i)));
            }
        }

        return new(nearness, [.. places.Select(all => all is null
            ? []
            : all.OrderBy(place => place.Range.Start).ToImmutableArray())]);
    }

    private static bool BeginsATag(Word word, IReadOnlyList<string> tags) =>
        word.Text is ['#', _, ..]
        && tags.Any(tag => SearchedText.Fold(tag).StartsWith(word.Text[1..], StringComparison.Ordinal));

    // The nearest there is in any of the texts, and only that: beside "edge"
    // itself, "knowledge" is not what was meant.
    private (Nearness Nearness, List<TextRange>?[] Places)? Find(Word word, IReadOnlyList<SearchedText> texts)
    {
        var words = new List<TextRange>?[texts.Count];
        var within = new List<TextRange>?[texts.Count];
        for (var i = 0; i < texts.Count; i++)
            (words[i], within[i]) = FindAsSpelled(word.Text, texts[i].Folded);

        if (words.Any(found => found is not null))
            return (Nearness.Word, words);
        if (within.Any(found => found is not null))
            return (Nearness.WithinAWord, within);
        if (word.Slips == 0)
            return null;

        List<TextRange>?[] close = [.. texts.Select(text => FindAlmost(word, text.Folded, isBeginning: false))];
        if (close.Any(found => found is not null))
            return (Nearness.CloseSpelling, close);
        if (!_mayBeUnfinished)
            return null;

        close = [.. texts.Select(text => FindAlmost(word, text.Folded, isBeginning: true))];
        return close.Any(found => found is not null) ? (Nearness.CloseBeginning, close) : null;
    }

    private static (List<TextRange>? Words, List<TextRange>? Within) FindAsSpelled(string word, string text)
    {
        List<TextRange>? words = null;
        List<TextRange>? within = null;
        for (var at = 0; (at = text.IndexOf(word, at, StringComparison.Ordinal)) >= 0; at += word.Length)
        {
            var isInside = at > 0 && char.IsLetterOrDigit(text[at - 1]) && char.IsLetterOrDigit(word[0]);
            var found = isInside ? within ??= [] : words ??= [];
            if (found.Count < MostPlaces)
                found.Add(new(at, at + word.Length));
            if (words?.Count == MostPlaces)
                break;
        }

        return (words, within);
    }

    // Spelling

    private static List<TextRange>? FindAlmost(Word word, string text, bool isBeginning)
    {
        List<TextRange>? found = null;
        for (var start = 0; start < text.Length; start++)
        {
            if (!char.IsLetter(text[start]))
                continue;

            // "low-energy" is looked at whole and in its parts.
            var end = start;
            var part = start;
            var hasParts = false;
            for (; end < text.Length && (char.IsLetterOrDigit(text[end]) || IsHyphenAt(text, end)); end++)
            {
                if (text[end] != '-')
                    continue;

                hasParts = true;
                AddIfClose(part, end);
                part = end + 1;
            }

            AddIfClose(part, end);
            if (hasParts)
                AddIfClose(start, end);
            if (found?.Count >= MostPlaces)
                break;
            start = end;
        }

        return found;

        void AddIfClose(int from, int to)
        {
            var longer = to - from - word.Text.Length;
            if (longer >= -word.Slips && (isBeginning || longer <= word.Slips)
                && IsClose(word.Text, text.AsSpan(from, to - from), word.Slips, isBeginning))
                (found ??= []).Add(new(from, to));
        }
    }

    private static bool IsHyphenAt(string text, int at) =>
        text[at] == '-' && at + 1 < text.Length && char.IsLetterOrDigit(text[at + 1]);

    /// <summary>
    /// Whether one word becomes the other in a few steps, each of them a
    /// letter changed, left out, put in, or swapped with the next. Known as
    /// the Damerau–Levenshtein distance.
    /// </summary>
    /// <param name="isBeginning">Whether b may go on after what becomes a.</param>
    private static bool IsClose(ReadOnlySpan<char> a, ReadOnlySpan<char> b, int most, bool isBeginning)
    {
        if (isBeginning && b.Length > a.Length + most)
            b = b[..(a.Length + most)];

        // What they begin and end with alike costs nothing.
        var same = a.CommonPrefixLength(b);
        a = a[same..];
        b = b[same..];
        while (!isBeginning && a.Length > 0 && b.Length > 0 && a[^1] == b[^1])
        {
            a = a[..^1];
            b = b[..^1];
        }

        if (a.Length == 0 || b.Length == 0)
            return Math.Max(a.Length, isBeginning ? 0 : b.Length) <= most;

        // steps[j] is the least from the letters of a so far to the first j of b.
        Span<int> beforeLast = stackalloc int[b.Length + 1];
        Span<int> last = stackalloc int[b.Length + 1];
        Span<int> steps = stackalloc int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
            last[j] = j;

        for (var i = 1; i <= a.Length; i++)
        {
            steps[0] = i;
            var least = i;
            for (var j = 1; j <= b.Length; j++)
            {
                steps[j] = Math.Min(
                    Math.Min(last[j], steps[j - 1]) + 1,
                    last[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    steps[j] = Math.Min(steps[j], beforeLast[j - 2] + 1);
                least = Math.Min(least, steps[j]);
            }

            if (least > most)
                return false;

            var reused = beforeLast;
            beforeLast = last;
            last = steps;
            steps = reused;
        }

        return isBeginning ? last.ContainsAnyInRange(0, most) : last[b.Length] <= most;
    }
}
