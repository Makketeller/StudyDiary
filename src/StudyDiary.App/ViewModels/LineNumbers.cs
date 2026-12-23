// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;
using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The numbers beside the lines of a manuscript, which reviewers point at.
/// They are no part of what it says, and only where they stand shows it.
/// </summary>
internal static class LineNumbers
{
    // Fewer could be the rows of a table, unless they are set small.
    private const int Fewest = 10;
    private const int FewestSmall = 4;

    private readonly record struct Number(int Value, TextRange Range, PageRect Box);

    /// <summary>
    /// The same letters with spaces for the line numbers, so that every letter
    /// keeps its place among them.
    /// </summary>
    public static ImmutableArray<PageLetter> TakeOut(ImmutableArray<PageLetter> letters)
    {
        var numbers = AtTheEdges(letters);
        if (numbers.Count < FewestSmall)
            return letters;

        var size = PageText.Median(letters.Where(letter => letter.HasPlace).Select(letter => letter.Box.Height));
        var without = letters.ToBuilder();
        while (numbers.Count > 0)
        {
            // Set to the left in some manuscripts and to the right in others.
            var one = numbers[0].Box;
            var column = numbers.Where(number => Math.Abs(number.Box.Left - one.Left) < 0.2 * size).ToList();
            var other = numbers.Where(number => Math.Abs(number.Box.Right - one.Right) < 0.2 * size).ToList();
            if (other.Count > column.Count)
                column = other;
            numbers.RemoveAll(column.Contains);

            var isSmall = PageText.Median(column.Select(number => number.Box.Height)) < 0.85 * size;
            if (column.Count < (isSmall ? FewestSmall : Fewest) || !CountOn(column))
                continue;

            foreach (var number in column)
            {
                for (var i = number.Range.Start; i < number.Range.End; i++)
                    without[i] = new(' ', default, 0);
                MarkBrokenWord(without, number.Range.Start);
            }
        }

        return without.ToImmutable();
    }

    // The numbers that begin or end a line with room beside them, or are one.
    private static List<Number> AtTheEdges(ImmutableArray<PageLetter> letters)
    {
        var numbers = new List<Number>();
        var start = 0;
        for (var i = 0; i <= letters.Length; i++)
        {
            if (i < letters.Length && letters[i].Character != '\n' && !letters[i].BreaksWord)
                continue;

            var placed = Enumerable.Range(start, i - start)
                .Where(at => letters[at].HasPlace && !char.IsWhiteSpace(letters[at].Character)).ToList();
            start = i + 1;

            // Next to each other: "5 1 Introduction" is line 5 with a heading.
            var first = placed
                .TakeWhile((at, i) => char.IsAsciiDigit(letters[at].Character) && at == placed[0] + i).ToList();
            Add(first, placed.Skip(first.Count).Take(1));
            var last = placed.AsEnumerable().Reverse()
                .TakeWhile((at, i) => char.IsAsciiDigit(letters[at].Character) && at == placed[^1] - i).Reverse().ToList();
            if (last.Count < placed.Count)
                Add(last, placed.SkipLast(last.Count).TakeLast(1));
        }

        return numbers;

        void Add(List<int> digits, IEnumerable<int> beside)
        {
            if (digits.Count is 0 or > 5)
                return;

            var box = digits.Select(at => letters[at].Box).Aggregate((all, next) => all.Union(next));
            var hasRoom = beside.All(at =>
                letters[at].Box.Left - box.Right > 0.5 * letters[at].Box.Height
                || box.Left - letters[at].Box.Right > 0.5 * letters[at].Box.Height);
            if (hasRoom)
                numbers.Add(new(
                    int.Parse(string.Concat(digits.Select(at => letters[at].Character)), CultureInfo.InvariantCulture),
                    new(digits[0], digits[^1] + 1), box));
        }
    }

    // Down the page by the same step, but for a few: a table's rows can come
    // between two of them.
    private static bool CountOn(List<Number> column)
    {
        var values = column.OrderBy(number => number.Box.Top).Select(number => number.Value).ToList();
        var steps = values.Zip(values.Skip(1), (a, b) => b - a).ToList();
        var usual = steps.GroupBy(step => step).MaxBy(group => group.Count())!;
        return usual.Key is > 0 and <= 10 && usual.Count() >= 0.8 * steps.Count;
    }

    // With a number after it, the engine takes the hyphen at the end of a line
    // for one within it.
    private static void MarkBrokenWord(ImmutableArray<PageLetter>.Builder letters, int number)
    {
        var before = number - 1;
        while (before > 0 && letters[before].Character is ' ')
            before--;
        if (before > 0 && letters[before] is { Character: '-', HasPlace: true } && char.IsLetter(letters[before - 1].Character))
            letters[before] = letters[before] with { BreaksWord = true };
    }
}
