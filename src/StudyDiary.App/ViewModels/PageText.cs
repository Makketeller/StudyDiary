// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Text;
using System.Text.RegularExpressions;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The text of one page of a PDF. A PDF holds placed letters and nothing else:
/// which of them make a line, a paragraph or a whole word is worked out here,
/// from where they stand.
/// </summary>
public sealed partial class PageText
{
    private readonly ImmutableArray<PageLetter> _letters;
    private readonly ImmutableArray<Line> _lines;
    private readonly HashSet<string> _wordsWithHyphen;

    // The page as it reads, for finding words in, and which letter each of its
    // characters is.
    private readonly string _running;
    private readonly ImmutableArray<int> _letterOf;

    public PageText(ImmutableArray<PageLetter> letters)
    {
        _letters = letters;
        _lines = LinesOf(letters);
        // Without the ones at the end of a line, which are what is asked about.
        _wordsWithHyphen = [.. WordWithHyphen()
            .Matches(string.Concat(letters.Select(letter => letter.BreaksWord ? '\n' : letter.Character)))
            .Select(match => match.Value.ToLowerInvariant())];
        (_running, _letterOf) = Read(new TextRange(0, letters.Length), paragraphBreak: " ");
    }

    public static PageText Empty { get; } = new([]);

    /// <summary>
    /// The whole page as it reads, in one line. <see cref="Find"/> finds any
    /// part of it.
    /// </summary>
    public string Words => _running;

    /// <summary>False for a scanned page, which is one picture.</summary>
    public bool HasText => !_lines.IsEmpty;

    // Lines

    /// <param name="TextRight">Where its text ends, without a fraction after it.</param>
    private readonly record struct Line(
        TextRange Range, PageRect Box, double Baseline, double Size, double TextRight);

    private static ImmutableArray<Line> LinesOf(ImmutableArray<PageLetter> letters)
    {
        var lines = ImmutableArray.CreateBuilder<Line>();
        var start = 0;
        for (var i = 0; i <= letters.Length; i++)
        {
            var isBreak = i == letters.Length || letters[i].Character == '\n' || letters[i].BreaksWord;
            if (!isBreak)
                continue;

            var end = i < letters.Length && letters[i].BreaksWord ? i + 1 : i;
            if (LineOf(letters, new TextRange(start, end)) is { } line)
            {
                if (lines.Count > 0 && StandsInTheLine(lines[^1], line))
                    lines[^1] = lines[^1] with
                    {
                        Range = lines[^1].Range with { End = end },
                        Box = lines[^1].Box with { Right = Math.Max(lines[^1].Box.Right, line.Box.Right) },
                    };
                else if (lines.Count > 0 && ContinuesOnTheSameLine(lines[^1], line))
                    lines[^1] = LineOf(letters, new TextRange(lines[^1].Range.Start, end))!.Value;
                else
                    lines.Add(line);
            }

            start = i + 1;
        }

        return lines.ToImmutable();
    }

    private static Line? LineOf(ImmutableArray<PageLetter> letters, TextRange range)
    {
        var placed = letters[range.Start..range.End]
            .Where(letter => letter.HasPlace && !char.IsWhiteSpace(letter.Character)).ToList();
        if (placed.Count == 0)
            return null;

        // The usual letter decides, so that one exponent or a tall sign does
        // not make the line look like another size.
        var size = Median(placed.Select(letter => letter.Box.Height));
        var baseline = Median(placed.Select(letter => letter.Baseline));
        var usual = placed.Where(letter => letter.Box.Height <= size * 1.2).ToList();
        var right = placed.Max(letter => letter.Box.Right);
        return new(
            range,
            new PageRect(
                placed.Min(letter => letter.Box.Left), Median(usual.Select(letter => letter.Box.Top)),
                right, Median(usual.Select(letter => letter.Box.Bottom))),
            baseline,
            size,
            right);
    }

    // A formula in a line has letters above and below it, which the engine
    // may take for lines of their own.
    private static bool ContinuesOnTheSameLine(Line line, Line next)
    {
        var shared = Math.Min(line.Box.Bottom, next.Box.Bottom) - Math.Max(line.Box.Top, next.Box.Top);
        var gap = next.Box.Left - line.Box.Right;
        return shared > 0.5 * Math.Min(line.Box.Height, next.Box.Height)
            && gap > -0.5 * line.Size && gap < 1.5 * line.Size;
    }

    // The parts of a fraction within a line: smaller letters, a little above
    // or below it, right after its text. The line keeps its own measures.
    private static bool StandsInTheLine(Line line, Line next) =>
        next.Size < 0.9 * line.Size
        && Math.Abs(next.Box.CentreY - line.Box.CentreY) < 0.8 * line.Size
        && next.Box.Left > line.TextRight - 0.5 * line.Size
        && next.Box.Left < line.Box.Right + 1.5 * line.Size;

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        return sorted[sorted.Count / 2];
    }

    private int LineAt(int letter)
    {
        for (var i = 0; i < _lines.Length; i++)
        {
            if (letter < _lines[i].Range.End)
                return i;
        }

        return _lines.Length - 1;
    }

    // Letters

    /// <summary>
    /// The letter under a point, or null on empty paper. Between two words or
    /// two lines of one paragraph is still text.
    /// </summary>
    public int? LetterAt(PagePoint point)
    {
        foreach (var line in _lines)
        {
            if (line.Box.Grow(0.25 * line.Size).Contains(point))
                return NearestIn(line, point.X);
        }

        return null;
    }

    /// <summary>
    /// The letter a selection reaches when it is dragged to a point: on empty
    /// paper, the nearest. Null on a page without text.
    /// </summary>
    public int? NearestLetter(PagePoint point)
    {
        if (LetterAt(point) is { } letter)
            return letter;
        if (_lines.IsEmpty)
            return null;

        // A line at the same height counts as nearer than one above it, or a
        // drag past the end of a line would jump.
        var nearest = _lines.MinBy(line =>
            Outside(point.X, line.Box.Left, line.Box.Right)
            + 4 * Outside(point.Y, line.Box.Top, line.Box.Bottom));
        return NearestIn(nearest, point.X);
    }

    private static double Outside(double value, double from, double to) =>
        Math.Max(0, Math.Max(from - value, value - to));

    private int NearestIn(Line line, double x)
    {
        var nearest = line.Range.Start;
        var distance = double.PositiveInfinity;
        for (var i = line.Range.Start; i < line.Range.End; i++)
        {
            var box = _letters[i].Box;
            if (_letters[i].HasPlace && Outside(x, box.Left, box.Right) is var away && away < distance)
                (nearest, distance) = (i, away);
        }

        return nearest;
    }

    /// <summary>Where some of the text is: one part for each of its lines.</summary>
    public ImmutableArray<PageRect> PlacesOf(TextRange range)
    {
        var places = ImmutableArray.CreateBuilder<PageRect>();
        foreach (var line in _lines)
        {
            var from = Math.Max(line.Range.Start, range.Start);
            var to = Math.Min(line.Range.End, range.End);
            var left = double.PositiveInfinity;
            var right = double.NegativeInfinity;
            for (var i = from; i < to; i++)
            {
                if (!_letters[i].HasPlace)
                    continue;

                left = Math.Min(left, _letters[i].Box.Left);
                right = Math.Max(right, _letters[i].Box.Right);
            }

            if (right > left)
                places.Add(line.Box with { Left = left, Right = right });
        }

        return places.ToImmutable();
    }

    /// <summary>
    /// The part of the page that holds all of the text, signs that stand out
    /// of their line included.
    /// </summary>
    public PageRect? AreaOf(TextRange range)
    {
        PageRect? area = null;
        foreach (var letter in _letters[range.Start..range.End].Where(letter => letter.HasPlace))
            area = area?.Union(letter.Box) ?? letter.Box;

        return area;
    }

    // Paragraphs

    // How far apart two lines of one paragraph can be, against the usual
    // distance on the page, and how much their letters can differ in size.
    private const double MostSpacing = 1.3;
    private const double MostDifference = 0.08;

    [GeneratedRegex(@"\A(\[\w{1,6}\]|\(?\w{1,3}[.)]|[•·▪◦–—-])\s")]
    private static partial Regex ListMark();

    /// <summary>The whole paragraph that a letter is in.</summary>
    public TextRange ParagraphAt(int letter)
    {
        var line = LineAt(letter);
        var (first, last) = BlockAround(line);
        var starts = StartsIn(first, last);

        var from = starts.Last(start => start <= line);
        var to = starts.FirstOrDefault(start => start > line, last + 1) - 1;
        return new(_lines[from].Range.Start, _lines[to].Range.End);
    }

    // Lines of one size under each other, with nothing larger between them
    // than the page puts between any two lines.
    private (int First, int Last) BlockAround(int line)
    {
        var spacing = UsualSpacing(line);
        var (first, last) = (line, line);
        while (first > 0 && AreTogether(_lines[first - 1], _lines[first], spacing))
            first--;
        while (last < _lines.Length - 1 && AreTogether(_lines[last], _lines[last + 1], spacing))
            last++;

        return (first, last);
    }

    private double UsualSpacing(int line)
    {
        var size = _lines[line].Size;
        var steps = new List<double>();
        for (var i = 1; i < _lines.Length; i++)
        {
            var step = _lines[i].Baseline - _lines[i - 1].Baseline;
            if (HaveOneSize(_lines[i], _lines[line]) && HaveOneSize(_lines[i - 1], _lines[line])
                && step > 0.5 * size && step < 2.5 * size)
                steps.Add(step);
        }

        return steps.Count > 0 ? Median(steps) : 1.2 * size;
    }

    private static bool HaveOneSize(Line a, Line b) =>
        Math.Abs(a.Size - b.Size) <= MostDifference * Math.Max(a.Size, b.Size);

    private static bool AreTogether(Line upper, Line lower, double spacing)
    {
        var step = lower.Baseline - upper.Baseline;
        var shared = Math.Min(upper.Box.Right, lower.Box.Right) - Math.Max(upper.Box.Left, lower.Box.Left);
        return HaveOneSize(upper, lower)
            && step > 0.3 * upper.Size && step <= MostSpacing * spacing
            // One last word can lie mostly before a first line that is pushed in.
            && (shared > 0.5 * Math.Min(upper.Box.Width, lower.Box.Width)
                || (shared > 0 && Math.Abs(upper.Box.Left - lower.Box.Left) < 3 * upper.Size));
    }

    // The lines of a block that begin a paragraph. Most lines begin at the same
    // place, and the one that does not is the first of its paragraph: pushed
    // in, or in a list of references pulled out.
    private List<int> StartsIn(int first, int last)
    {
        var starts = new List<int> { first };
        if (last - first < 2)
        {
            if (last > first && HasListMark(last) && HasListMark(first))
                starts.Add(last);
            return starts;
        }

        var size = _lines[first].Size;
        var lines = _lines[first..(last + 1)];
        var right = MostCommon(lines.Select(line => line.Box.Right), within: 0.4 * size);
        var isJustified = lines.Count(line => Math.Abs(line.Box.Right - right) < 0.4 * size) > lines.Length / 2;
        // What follows a full line goes on with it, so those lines show where
        // text goes on. In a list of references of two lines each, as many
        // begin at the one place as at the other.
        var goingOn = lines.Where((_, i) => i > 0 && !EndedEarly(first + i)).Select(line => line.Box.Left);
        var left = MostCommon(goingOn.DefaultIfEmpty(lines[0].Box.Left), within: 0.4 * size);

        for (var i = first + 1; i <= last; i++)
        {
            var isOutOfLine = Math.Abs(_lines[i].Box.Left - left) > 0.4 * size;
            var wasOutOfLine = Math.Abs(_lines[i - 1].Box.Left - left) > 0.4 * size;
            var step = _lines[i].Box.Left - _lines[i - 1].Box.Left;
            var goesOnAfterAMark = step > 0.4 * size && HasListMark(i - 1) && !HasListMark(i);
            // Two in a row at another place are a list's text and not two
            // paragraphs of one line, unless the first of them ended early.
            if ((isOutOfLine && !goesOnAfterAMark
                    && (!wasOutOfLine || EndedEarly(i) || HasListMark(i) || Math.Abs(step) > 0.4 * size))
                || (EndedEarly(i) && StartsLikeASentence(i))
                || (HasListMark(i) && HasListMark(starts[^1])
                    // A sentence can go on with "4." on a new line, but not under the mark.
                    && _lines[i].Box.Left < _lines[starts[^1]].Box.Left + 0.4 * size))
                starts.Add(i);
        }

        return starts;

        // Whether the line before this one did, with room left for a word.
        bool EndedEarly(int line) => isJustified && _lines[line - 1].Box.Right < right - 2 * size;
    }

    private static double MostCommon(IEnumerable<double> values, double within)
    {
        var all = values.ToList();
        return all.MaxBy(value => all.Count(other => Math.Abs(other - value) <= within));
    }

    private string TextOf(int line) => string.Concat(
        _letters[_lines[line].Range.Start.._lines[line].Range.End].Select(letter => letter.Character)).TrimStart();

    private bool HasListMark(int line) => ListMark().IsMatch(TextOf(line));

    private bool StartsLikeASentence(int line) =>
        TextOf(line) is [var letter, ..] && (char.IsUpper(letter) || char.IsDigit(letter));

    // Reading

    /// <summary>
    /// The text as it reads: words broken at the end of a line made whole,
    /// lines joined, and an empty line between paragraphs.
    /// </summary>
    public string Read(TextRange range) => Read(range, "\n\n").Text.Trim();

    private (string Text, ImmutableArray<int> LetterOf) Read(TextRange range, string paragraphBreak)
    {
        var text = new StringBuilder();
        var letterOf = ImmutableArray.CreateBuilder<int>();

        for (var i = 0; i < _lines.Length; i++)
        {
            var from = Math.Max(_lines[i].Range.Start, range.Start);
            var to = Math.Min(_lines[i].Range.End, range.End);
            if (from >= to)
                continue;

            for (var letter = from; letter < to; letter++)
            {
                if (_letters[letter].BreaksWord)
                {
                    if (letter + 1 >= range.End || i + 1 >= _lines.Length || BelongsToTheWord(letter, i + 1))
                        Add("-", letter);
                }
                else
                {
                    Add(Plain(_letters[letter].Character), letter);
                }
            }

            if (to < range.End && i + 1 < _lines.Length && !_letters[to - 1].BreaksWord)
                Add(IsNewParagraph(i + 1) ? paragraphBreak : " ", to - 1);
        }

        return (text.ToString(), letterOf.ToImmutable());

        void Add(string added, int letter)
        {
            // Never two spaces, nor one before a paragraph's end.
            if (added.Length > 0 && char.IsWhiteSpace(added[0]))
            {
                while (text.Length > 0 && text[^1] == ' ')
                {
                    text.Length--;
                    letterOf.RemoveAt(letterOf.Count - 1);
                }

                if (text.Length == 0 || text[^1] == '\n')
                    return;
            }

            if (text.Length > 0 && letterOf[^1] == letter - 1 && WithAccent(text[^1], added) is { } whole)
            {
                text[^1] = whole;
                letterOf[^1] = letter;
                return;
            }

            text.Append(added);
            letterOf.AddRange(Enumerable.Repeat(letter, added.Length));
        }
    }

    private bool IsNewParagraph(int line)
    {
        var (first, last) = BlockAround(line);
        return StartsIn(first, last).Contains(line);
    }

    // Letters that a font sets as one, and marks no reader sees.
    private static string Plain(char letter) => letter switch
    {
        >= '\uFB00' and <= '\uFB06' => letter.ToString().Normalize(NormalizationForm.FormKC),
        '\u00AD' or '\uFFFE' or '\uFEFF' => "",
        _ when char.IsSurrogate(letter) => letter.ToString(),
        _ when char.IsWhiteSpace(letter) => " ",
        _ when char.IsControl(letter) => "",
        _ => letter.ToString(),
    };

    // Older LaTeX sets "ö" as two signs, the dots and then the letter. A hat or
    // a tilde set like that is mostly an operator's, and stays by itself.
    private static char? WithAccent(char accent, string letter)
    {
        char? mark = accent switch
        {
            '\u00A8' => '\u0308', // two dots
            '\u00B4' => '\u0301', // acute
            '\u02DA' => '\u030A', // ring
            '\u02C7' => '\u030C', // caron
            _ => null,
        };
        if (mark is null || letter is not [var plain] || !char.IsLetter(plain))
            return null;

        // An "i" loses its own dot under an accent.
        var whole = $"{(plain == 'ı' ? 'i' : plain)}{mark}".Normalize(NormalizationForm.FormC);
        return whole is [var one] ? one : null;
    }

    [GeneratedRegex(@"\w+-\w+")]
    private static partial Regex WordWithHyphen();

    [GeneratedRegex(@"\w+\z")]
    private static partial Regex LastWord();

    [GeneratedRegex(@"\A\w+")]
    private static partial Regex FirstWord();

    // "two-" at the end of a line may be the start of "two-dimensional". The
    // hyphen stays if the page has the word with one elsewhere, or if what
    // follows is no small letter.
    private bool BelongsToTheWord(int hyphen, int nextLine)
    {
        var line = _lines[nextLine - 1].Range;
        var before = LastWord().Match(string.Concat(
            _letters[line.Start..hyphen].Select(letter => letter.Character))).Value;
        var after = FirstWord().Match(TextOf(nextLine)).Value;

        return after.Length == 0 || !char.IsLower(after[0]) || (before.Length > 0 && !char.IsLetter(before[^1]))
            || _wordsWithHyphen.Contains($"{before}-{after}".ToLowerInvariant());
    }

    // Finding

    /// <summary>
    /// Everywhere the words are, small and capital letters alike, also where
    /// they go on to the next line.
    /// </summary>
    public ImmutableArray<TextRange> Find(string words)
    {
        ArgumentNullException.ThrowIfNull(words);

        var wanted = string.Join(' ', words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (wanted.Length == 0)
            return [];

        var found = ImmutableArray.CreateBuilder<TextRange>();
        for (var at = 0; (at = _running.IndexOf(wanted, at, StringComparison.OrdinalIgnoreCase)) >= 0; at += wanted.Length)
            found.Add(new(_letterOf[at], _letterOf[at + wanted.Length - 1] + 1));

        return found.ToImmutable();
    }
}
