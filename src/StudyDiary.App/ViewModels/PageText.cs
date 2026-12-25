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
        letters = LineNumbers.TakeOut(JoinedLetters.PutIn(TexLetters.PutIn(letters)));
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

    /// <param name="Box">As high as its usual letter.</param>
    /// <param name="TextRight">Where its text ends, without a fraction after it.</param>
    /// <param name="Reach">As high as all there is in it, such as a sum with its limits.</param>
    private readonly record struct Line(
        TextRange Range, PageRect Box, double Baseline, double Size, double TextRight, PageRect Reach);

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
                if (lines.Count > 0 && (StandsInTheLine(letters, lines[^1], line) || IsLimitIn(letters, lines[^1], line)))
                    lines[^1] = lines[^1] with
                    {
                        Range = lines[^1].Range with { End = end },
                        Box = lines[^1].Box with { Right = Math.Max(lines[^1].Box.Right, line.Box.Right) },
                        Reach = lines[^1].Reach.Union(line.Reach),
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
            right,
            placed.Select(letter => letter.Reach).Aggregate((all, box) => all.Union(box)));
    }

    // A formula in a line has letters above and below it, which the engine
    // may take for lines of their own.
    private static bool ContinuesOnTheSameLine(Line line, Line next)
    {
        var shared = Math.Min(line.Box.Bottom, next.Box.Bottom) - Math.Max(line.Box.Top, next.Box.Top);
        var gap = next.Box.Left - line.Box.Right;
        // Of two small numbers above each other, the lower one begins further
        // left than where the upper one ended.
        var isOneLine = HaveOneSize(line, next) && Math.Abs(line.Baseline - next.Baseline) < 0.1 * line.Size;
        return shared > 0.5 * Math.Min(line.Box.Height, next.Box.Height)
            && gap > (isOneLine ? -2.5 : -0.5) * line.Size && gap < 1.5 * line.Size;
    }

    // The parts of a fraction within a line: smaller letters, a little above
    // or below it, right after its text or under the end of it, where the top
    // of the fraction already is. The line keeps its own measures.
    private static bool StandsInTheLine(ImmutableArray<PageLetter> letters, Line line, Line next)
    {
        var isMath = letters[next.Range.Start..next.Range.End].Any(letter => letter.IsMath);
        // A root is drawn as one tall sign, in a font that can say it is as high as any.
        var isTallSign = (IsRoot(letters, next) || (isMath && next.Size > 1.5 * line.Size))
            && next.Box.Width < 2 * line.Size
            && next.Box.Top < line.Box.Bottom && line.Box.Top < next.Box.Bottom;
        return (isTallSign
                || (next.Size < 0.9 * line.Size
                    && Math.Abs(next.Box.CentreY - line.Box.CentreY) < 0.8 * line.Size))
            && next.Box.Left > line.TextRight - 2 * line.Size
            // Above a wide denominator, the top stands well to the right.
            && next.Box.Left < line.Box.Right + (isMath ? 4 : 1.5) * line.Size;
    }

    private static bool IsRoot(ImmutableArray<PageLetter> letters, Line line) =>
        letters[line.Range.Start..line.Range.End]
            .All(letter => letter.Character == FormulaInText.Root || char.IsWhiteSpace(letter.Character));

    // What stands above or below a sum or an integral in a line: smaller
    // letters around one of the last signs of what came before them.
    private static bool IsLimitIn(ImmutableArray<PageLetter> letters, Line line, Line next)
    {
        if (next.Size >= 0.9 * line.Size
            || Math.Abs(next.Box.CentreY - line.Box.CentreY) > 1.9 * line.Size
            || next.Box.Width > 6 * line.Size)
            return false;

        const int Last = 6;
        for (var (i, seen) = (line.Range.End - 1, 0); i >= line.Range.Start && seen < Last; i--)
        {
            if (!letters[i].HasPlace)
                continue;

            seen++;
            if (letters[i].IsMath && Outside(letters[i].Box.CentreX, next.Box.Left, next.Box.Right) < line.Size)
                return true;
        }

        return false;
    }

    internal static double Median(IEnumerable<double> values)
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
            area = area?.Union(letter.Reach) ?? letter.Reach;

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
    public TextRange ParagraphAt(int letter) => RangeOf(ParagraphOf(LineAt(letter)));

    /// <summary>A letter of each paragraph, from the page's first to its last.</summary>
    public IEnumerable<int> ParagraphLetters => Paragraphs.Select(paragraph =>
    {
        var range = RangeOf(paragraph);
        return Enumerable.Range(range.Start, range.End - range.Start).First(i => _letters[i].HasPlace);
    });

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

    private static bool HaveOneSize(Line a, Line b) => HaveOneSize(a.Size, b.Size);

    private static bool HaveOneSize(double a, double b) => Math.Abs(a - b) <= MostDifference * Math.Max(a, b);

    private bool AreTogether(Line upper, Line lower, double spacing)
    {
        var step = lower.Baseline - upper.Baseline;
        // A tall sign pushes the lines around it apart. Not a formula on a
        // line of its own, which has more room around it than that.
        if (step > MostSpacing * spacing && !IsFormula(upper) && !IsFormula(lower))
            step -= Math.Min(
                spacing,
                Math.Max(0, upper.Reach.Bottom - upper.Box.Bottom) + Math.Max(0, lower.Box.Top - lower.Reach.Top));
        var shared = Math.Min(upper.Box.Right, lower.Box.Right) - Math.Max(upper.Box.Left, lower.Box.Left);
        // Set in the middle under some text, it is on a line of its own.
        var standsApart = Math.Abs(upper.Box.Left - lower.Box.Left) > 3 * upper.Size
            && IsFormula(upper) != IsFormula(lower);
        return HaveOneSize(upper, lower) && !standsApart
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

    // Paragraphs that go on in another column (see WholeParagraph)

    [GeneratedRegex(@"\A(fig(ure|\.)|table|tab\.|algorithm|listing|scheme|box)\s*\d", RegexOptions.IgnoreCase)]
    private static partial Regex Caption();

    // What ends a sentence, with the marks and the numbers of notes after it.
    [GeneratedRegex(@"[.!?:;][\d,\[\])”’""'*†‡§]*\z")]
    private static partial Regex SentenceEnd();

    private readonly record struct Paragraph(int First, int Last);

    private Paragraph ParagraphOf(int line)
    {
        var (first, last) = BlockAround(line);
        var starts = StartsIn(first, last);
        return new(
            starts.Last(start => start <= line),
            starts.FirstOrDefault(start => start > line, last + 1) - 1);
    }

    private Paragraph ParagraphOf(TextRange range) => ParagraphOf(LineAt(range.Start));

    private TextRange RangeOf(Paragraph paragraph) =>
        new(_lines[paragraph.First].Range.Start, _lines[paragraph.Last].Range.End);

    private ImmutableArray<Paragraph> Paragraphs
    {
        get
        {
            if (!field.IsDefault)
                return field;

            var all = ImmutableArray.CreateBuilder<Paragraph>();
            for (var line = 0; line < _lines.Length; line = all[^1].Last + 1)
                all.Add(ParagraphOf(line));
            return field = all.ToImmutable();
        }
    }

    // Running text of a size, and not a heading, a caption, a page's number or
    // a formula. The end of a paragraph can be one line, and then has its full
    // stop.
    private bool IsRunningText(Paragraph paragraph, double size) =>
        HaveOneSize(_lines[paragraph.First].Size, size)
        && !Caption().IsMatch(TextOf(paragraph.First))
        && !IsFormula(_lines[paragraph.First])
        && (paragraph.Last > paragraph.First
            || (TextOf(paragraph.First) is [var letter, ..] && char.IsLower(letter)
                && SentenceEnd().IsMatch(TextOf(paragraph.First).TrimEnd())));

    /// <summary>How large its letters are.</summary>
    public double SizeOf(TextRange paragraph) => _lines[LineAt(paragraph.Start)].Size;

    /// <summary>The first paragraph of running text of a size, or null.</summary>
    public TextRange? FirstText(double size) => TextIn(Paragraphs, size);

    /// <summary>
    /// The last one that ends its column. A page's heading can come last in a
    /// PDF, and all of the text is under it.
    /// </summary>
    public TextRange? LastText(double size) => TextIn(Paragraphs.Reverse().Where(EndsItsColumn), size);

    /// <summary>The next one like this paragraph in a later column, or null.</summary>
    public TextRange? TextAfter(TextRange range)
    {
        var paragraph = ParagraphOf(range);
        return TextIn(
            Paragraphs.Where(other => other.First > paragraph.First && IsInALaterColumn(paragraph, other)), SizeOf(range));
    }

    /// <summary>The one before it that ends an earlier column.</summary>
    public TextRange? TextBefore(TextRange range)
    {
        var paragraph = ParagraphOf(range);
        return TextIn(
            Paragraphs.Reverse().Where(other =>
                other.First < paragraph.First && EndsItsColumn(other) && IsInALaterColumn(other, paragraph)),
            SizeOf(range));
    }

    private TextRange? TextIn(IEnumerable<Paragraph> paragraphs, double size)
    {
        foreach (var paragraph in paragraphs.Where(paragraph => IsRunningText(paragraph, size)))
            return RangeOf(paragraph);

        return null;
    }

    private bool EndsItsColumn(Paragraph paragraph)
    {
        var last = _lines[paragraph.Last];
        return !Paragraphs.Any(other =>
            IsRunningText(other, last.Size)
            && _lines[other.First].Box.Top > last.Box.Bottom - 0.5 * last.Size
            && _lines[other.First].Box.Left < last.Box.Right && last.Box.Left < _lines[other.First].Box.Right);
    }

    /// <summary>
    /// Whether a paragraph stops in the middle of a sentence, at the end of a
    /// full line and of its column. A heading has only one line.
    /// </summary>
    public bool BreaksOff(TextRange paragraph)
    {
        var (first, last) = ParagraphOf(paragraph);
        return last > first
            && EndsItsColumn(new(first, last))
            && !Caption().IsMatch(TextOf(first))
            && !SentenceEnd().IsMatch(TextOf(last).TrimEnd())
            && _lines[last].Box.Right > _lines[first..last].Max(line => line.Box.Right) - 2 * _lines[last].Size;
    }

    /// <summary>
    /// Whether a paragraph can be the rest of another: its first line is not
    /// pushed in, and has no mark of a list.
    /// </summary>
    public bool CanGoOn(TextRange paragraph)
    {
        var (first, last) = ParagraphOf(paragraph);
        return IsRunningText(new(first, last), _lines[first].Size)
            && !HasListMark(first)
            && (last == first || Math.Abs(_lines[first].Box.Left - _lines[first + 1].Box.Left) < 0.4 * _lines[first].Size);
    }

    // Further right, and not below.
    private bool IsInALaterColumn(Paragraph paragraph, Paragraph other)
    {
        var (first, last) = (_lines[paragraph.First], _lines[paragraph.Last]);
        var right = _lines[paragraph.First..(paragraph.Last + 1)].Max(line => line.Box.Right);
        return _lines[other.First].Box.Left > right - first.Size && _lines[other.First].Box.Top < last.Box.Top;
    }

    // Formulas on lines of their own

    [GeneratedRegex(@"\A\s*\((?=\w*\d)[\w.]{1,7}\)\s*\z")]
    private static partial Regex FormulaNumber();

    private const string Signs = "=<>≤≥≈≃≅∼≡≠∑∫∏√∂∇±∓×→∝∞⟨⟩";

    /// <summary>
    /// The part of the page with the whole formula a letter is in, or null for
    /// a letter in text, a formula in a line of text included.
    /// </summary>
    public PageRect? FormulaAt(int letter)
    {
        var line = LineAt(letter);
        if (!IsFormula(_lines[line]) || IsInText(line))
            return null;

        // The engine gives a fraction or a sum as several lines after each other.
        var (first, last) = (line, line);
        var area = AreaWithoutNumber(line);
        var hasNumber = HasFormulaNumber(line);
        var hasGrown = true;
        while (hasGrown)
        {
            hasGrown = false;
            while (first > 0 && Belongs(first - 1))
                (area, hasGrown) = (Join(--first), true);
            while (last < _lines.Length - 1 && Belongs(last + 1))
                (area, hasGrown) = (Join(++last), true);
        }

        var hasSign = Enumerable.Range(first, last - first + 1).Any(i => _letters[_lines[i].Range.Start.._lines[i].Range.End]
            .Any(sign => sign.IsMath || Signs.Contains(sign.Character)));
        return hasSign ? area : null;

        PageRect? Join(int i)
        {
            hasNumber |= HasFormulaNumber(i);
            return AreaWithoutNumber(i) is not { } more ? area : area?.Union(more) ?? more;
        }

        bool Belongs(int i)
        {
            var other = _lines[i];
            // The font of the largest signs is far higher than any of them.
            var reach = other.Size > 1.5 * _lines[line].Size ? other.Reach : other.Reach.Union(other.Box);
            if (area is not { } so)
                return IsFormula(other);

            var size = Math.Max(other.Size, _lines[line].Size);
            // A number ends a formula, unless what is under it goes on with a sign.
            if (i > last && reach.CentreY > so.Bottom && hasNumber && !BeginsWithASign(i))
                return false;
            if (i < first && reach.CentreY < so.Top && HasFormulaNumber(i) && !BeginsWithASign(first))
                return false;
            if (FormulaNumber().IsMatch(TextOf(i)))
                return Outside(reach.CentreY, so.Top, so.Bottom) < 3 * size;

            var across = Math.Max(0, Math.Max(reach.Left - so.Right, so.Left - reach.Right));
            // A word such as "otherwise" stands beside the rest, and text under it.
            var isBeside = reach.CentreY > so.Top && reach.CentreY < so.Bottom && reach.Width < 20 * size;
            var down = Math.Max(0, Math.Max(reach.Top - so.Bottom, so.Top - reach.Bottom));
            // The top of a wide fraction can stand far from what is before it.
            return across < (down == 0 ? 8 : 4) * size
                && (isBeside || (IsFormula(other) && !IsInText(i) && down < 1.7 * size));
        }
    }

    private bool BeginsWithASign(int line) =>
        TextOf(line) is [var sign, ..] && (Signs.Contains(sign) || sign is '+' or '-' or '−' or '·');

    // At the end of the line with room before it, or a line of its own.
    private int? FormulaNumberIn(int line)
    {
        var range = _lines[line].Range;
        var text = string.Concat(_letters[range.Start..range.End].Select(letter => letter.Character));
        var open = text.LastIndexOf('(');
        if (open < 0 || !FormulaNumber().IsMatch(text[open..]))
            return null;

        var before = AreaOf(range with { End = range.Start + open });
        var hasRoom = before is null || _letters[range.Start + open].Box.Left - before.Value.Right > _lines[line].Size;
        return hasRoom ? range.Start + open : null;
    }

    private bool HasFormulaNumber(int line) => FormulaNumberIn(line) is not null;

    private PageRect? AreaWithoutNumber(int line) =>
        AreaOf(_lines[line].Range with { End = FormulaNumberIn(line) ?? _lines[line].Range.End });

    // Part of a paragraph with words in it, such as its last line.
    private bool IsInText(int line)
    {
        var (first, last) = BlockAround(line);
        return _lines[first..(last + 1)].Any(other => !IsFormula(other));
    }

    // Few of its letters are in words. Those of variables are not: they come
    // from another font, or stand alone. Neither is the name of a function,
    // which its bracket or its variable follows at once.
    private bool IsFormula(Line line)
    {
        var (all, inWords, word) = (0, 0, 0);
        for (var i = line.Range.Start; i <= line.Range.End; i++)
        {
            var isInside = i < line.Range.End;
            if (isInside && _letters[i].HasPlace && !char.IsWhiteSpace(_letters[i].Character))
                all++;
            if (isInside && !_letters[i].IsMath && char.IsLetter(_letters[i].Character))
            {
                word++;
                continue;
            }

            var isName = isInside && (_letters[i].IsMath || _letters[i].Character is '(' || char.IsDigit(_letters[i].Character));
            if (word >= 3 && !isName)
                inWords += word;
            word = 0;
        }

        return inWords <= 0.4 * all;
    }

    private string TextOf(int line) => string.Concat(
        _letters[_lines[line].Range.Start.._lines[line].Range.End].Select(letter => letter.Character)).TrimStart();

    private bool HasListMark(int line) => ListMark().IsMatch(TextOf(line));

    private bool StartsLikeASentence(int line) =>
        TextOf(line) is [var letter, ..] && (char.IsUpper(letter) || char.IsDigit(letter));

    // Reading

    /// <summary>
    /// The text as it reads: words broken at the end of a line made whole,
    /// lines joined, an empty line between paragraphs, and formulas as
    /// <see cref="FormulaInText"/> writes them.
    /// </summary>
    public string Read(TextRange range) => Read(range, "\n\n", writesFormulas: true).Text.Trim();

    private (string Text, ImmutableArray<int> LetterOf) Read(
        TextRange range, string paragraphBreak, bool writesFormulas = false)
    {
        var text = new StringBuilder();
        var letterOf = ImmutableArray.CreateBuilder<int>();

        for (var i = 0; i < _lines.Length; i++)
        {
            var from = Math.Max(_lines[i].Range.Start, range.Start);
            var to = Math.Min(_lines[i].Range.End, range.End);
            if (from >= to)
                continue;

            // Not in what is searched, where "m2" is typed as it is.
            var written = writesFormulas
                ? FormulaInText.Write(_letters, new(from, to), _lines[i].Baseline, _lines[i].Size)
                : ImmutableDictionary<int, string>.Empty;
            for (var letter = from; letter < to; letter++)
            {
                if (_letters[letter].BreaksWord)
                {
                    if (letter + 1 >= range.End || i + 1 >= _lines.Length || BelongsToTheWord(letter, i + 1))
                        Add("-", letter);
                }
                else
                {
                    Add(written.GetValueOrDefault(letter) ?? Plain(_letters[letter].Character), letter);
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

    // Letters that a font sets as one, and marks no reader sees. The letters are
    // written out: Normalize could take them apart too, but on Linux it asks a
    // library of the system's, which is not the same on every computer.
    internal static string Plain(char letter) => letter switch
    {
        '\uFB00' => "ff",
        '\uFB01' => "fi",
        '\uFB02' => "fl",
        '\uFB03' => "ffi",
        '\uFB04' => "ffl",
        '\uFB05' or '\uFB06' => "st",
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
