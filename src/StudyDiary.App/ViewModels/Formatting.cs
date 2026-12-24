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
/// What each formatting button does to the text: it writes the markdown a
/// person would have typed (DESIGN §9), and pressing the same button again
/// takes it away. Each is a function from a text to a text, so nothing here
/// knows about the box being typed in.
/// </summary>
public static partial class Formatting
{
    private const int SmallestHeading = 3;

    // One change to the text. Places are those before any of the changes.
    private readonly record struct Change(int At, int Remove, string Insert);

    private readonly record struct Line(int Start, int End);

    // What makes a line a heading or a list item, with the space before it.
    [GeneratedRegex(@"^[ \t]*(?:(?<heading>\#{1,6})|(?<bullet>[-*+])|(?<number>\d{1,9}[.)]))(?:[ \t]+|$)")]
    private static partial Regex LineMark();

    // The same, and quotes, as often as they follow each other.
    [GeneratedRegex(@"^[ \t]*(?:(?:\#{1,6}|>|[-*+]|\d{1,9}[.)])[ \t]+)*")]
    private static partial Regex LineMarks();

    [GeneratedRegex(@"^[ \t]*(?<fence>`{3,})")]
    private static partial Regex FenceLine();

    // Marks around words

    public static SelectedText Bold(SelectedText from) => Mark(from, "**", run => run >= 2);

    // Three asterisks are bold and italic at once, and two are only bold.
    public static SelectedText Italic(SelectedText from) => Mark(from, "*", run => run is 1 or 3);

    private static SelectedText Mark(SelectedText from, string mark, Func<int, bool> isOn)
    {
        var text = from.Text;

        // With nothing selected the cursor waits between two marks.
        if (from.Start == from.End)
        {
            var at = from.Start;
            return isOn(RunAround(text, at, at, mark[0]))
                ? Apply(from, [new(at - mark.Length, mark.Length, ""), new(at, mark.Length, "")])
                : new(text.Insert(at, mark + mark), at + mark.Length, at + mark.Length);
        }

        // Line by line, because a mark does not reach across an empty line.
        var pieces = LinesOf(from).Select(line => WordsIn(from, line)).Where(piece => piece.Start < piece.End).ToList();
        var turnOff = pieces.All(piece => IsMarked(piece));
        var changes = new List<Change>();

        foreach (var (start, end) in pieces.Where(piece => turnOff || !IsMarked(piece)))
        {
            if (!turnOff)
                changes.AddRange([new(start, 0, mark), new(end, 0, mark)]);
            else if (isOn(RunAround(text, start, end, mark[0])))
                changes.AddRange([new(start - mark.Length, mark.Length, ""), new(end, mark.Length, "")]);
            else
                changes.AddRange([new(start, mark.Length, ""), new(end - mark.Length, mark.Length, "")]);
        }

        return Apply(from, changes);

        // The marks count whether they were selected with the words or not.
        bool IsMarked(Line piece) =>
            isOn(RunAround(text, piece.Start, piece.End, mark[0])) || isOn(RunInside(text, piece.Start, piece.End, mark[0]));
    }

    // The selected words of a line, without white space at the ends, which
    // would keep the mark from working, and without what makes it a list item
    // or a heading: "**- a**" is no list.
    private static Line WordsIn(SelectedText from, Line line)
    {
        var words = line.Start + LineMarks().Match(from.Text[line.Start..line.End]).Length;
        var start = Math.Max(from.Start, words);
        var end = Math.Min(from.End, line.End);

        while (start < end && char.IsWhiteSpace(from.Text[start]))
            start++;
        while (end > start && char.IsWhiteSpace(from.Text[end - 1]))
            end--;

        return new(start, end);
    }

    // How many of the character stand on both sides, just outside.
    private static int RunAround(string text, int start, int end, char mark)
    {
        var run = 0;
        while (start - run > 0 && end + run < text.Length && text[start - run - 1] == mark && text[end + run] == mark)
            run++;
        return run;
    }

    // The same, just inside.
    private static int RunInside(string text, int start, int end, char mark)
    {
        var run = 0;
        while (end - start > 2 * run + 2 && text[start + run] == mark && text[end - run - 1] == mark)
            run++;
        return run;
    }

    /// <summary>
    /// The selection becomes the link's words, or its address when it is one.
    /// The cursor goes to the half that is missing.
    /// </summary>
    public static SelectedText Link(SelectedText from)
    {
        var selected = from.Text[from.Start..from.End];
        var words = selected.Trim();
        var start = from.Start + (selected.Length - selected.TrimStart().Length);
        var isAddress = WebAddress.Read(words) is not null;

        var link = isAddress ? $"[]({words})" : $"[{words}]()";
        var cursor = start + (isAddress || words == "" ? 1 : link.Length - 1);
        return new(from.Text.Remove(start, words.Length).Insert(start, link), cursor, cursor);
    }

    // Images

    // Whatever markdown would read as something other than a letter.
    [GeneratedRegex(@"[\\\[\]`*<&$~]|(?<![^\W_])_|_(?![^\W_])")]
    private static partial Regex MarksInALabel();

    /// <summary>What stands in a body for an attachment.</summary>
    public static string ImageReference(string label, string name) =>
        $"![{MarksInALabel().Replace(label.ReplaceLineEndings(" "), @"\$0")}]({name})";

    /// <summary>What stands in a body for an attachment of which parts are hidden.</summary>
    public static string ImageReference(string label, string name, ImmutableArray<HiddenPart> hidden) =>
        ImageReference(label, name) is var plain && hidden.Length == 0
            ? plain
            : $"{plain[..^1]} \"{HiddenPartsText.Write(hidden)}\")";

    /// <summary>What stands in a body for a drawn molecule.</summary>
    public static string MoleculeReference(string label, string code) => ImageReference(label, MoleculeText.AddressOf(code));

    /// <summary>What stands in a body for a graph.</summary>
    public static string GraphReference(Graph graph) =>
        ImageReference(GraphText.LabelOf(graph), GraphText.AddressOf(GraphText.CodeOf(graph)));

    /// <summary>The text with another molecule wherever this one was.</summary>
    public static string ChangeMolecule(string text, string code, string reference) =>
        Replace(text, ImageKind.Molecule, code, reference);

    /// <summary>The same for a graph.</summary>
    public static string ChangeGraph(string text, string code, string reference) =>
        Replace(text, ImageKind.Graph, code, reference);

    private static string Replace(string text, ImageKind kind, string code, string reference)
    {
        // From the last to the first, so the places of the others hold.
        foreach (var place in MarkdownReader.ImagesIn(text).Where(place => place.Kind == kind && place.Name == code).Reverse())
            text = text[..place.Open] + reference + text[place.End..];

        return text;
    }

    /// <summary>
    /// The text with these parts of one of its images hidden, and no others.
    /// Everything else in it stays as it was typed.
    /// </summary>
    public static string HideParts(string text, string name, ImmutableArray<HiddenPart> hidden)
    {
        // From the last to the first, so the places of the others hold.
        foreach (var image in MarkdownReader.ImagesIn(text).Where(image => image.Name == name).Reverse())
        {
            var written = hidden.Length == 0 ? "" : $" \"{HiddenPartsText.Write(hidden)}\"";
            text = text[..image.AfterName] + written + text[image.Close..];
        }

        return text;
    }

    /// <summary>
    /// Takes an image out of the answer and puts it below the question. One
    /// that is in the question already stays where it is, in both.
    /// </summary>
    public static (string Question, string Answer) MoveToQuestion(string question, string answer, string name)
    {
        var places = MarkdownReader.ImagesIn(answer).Where(image => image.Name == name).ToList();
        if (places.Count == 0 || MarkdownReader.ImagesIn(question).Any(image => image.Name == name))
            return (question, answer);

        var figure = answer[places[0].Open..(places[0].Close + 1)];
        // From the last to the first, so the places of the others hold.
        foreach (var image in Enumerable.Reverse(places))
            answer = WithoutImage(answer, image);

        return (BelowIt(question, figure), answer);
    }

    /// <summary>The figure below the question, or alone when there is none.</summary>
    public static string BelowIt(string question, string figure) =>
        string.IsNullOrWhiteSpace(question) ? figure : $"{question.TrimEnd()}\n\n{figure}";

    // One that had its lines to itself leaves a single gap behind it.
    private static string WithoutImage(string text, ImagePlace image)
    {
        var (before, after) = (text[..image.Open], text[(image.Close + 1)..]);
        var (start, end) = (before.TrimEnd(), after.TrimStart());
        var isAlone = (start == "" || before[start.Length..].Contains('\n'))
            && (end == "" || after[..^end.Length].Contains('\n'));
        if (!isAlone)
            return before + after;

        return start == "" ? end
            : end == "" ? start
            : $"{start}\n\n{end}";
    }

    /// <summary>Puts words where the selection was, and the cursor after them.</summary>
    public static SelectedText Insert(SelectedText from, string words) => new(
        from.Text.Remove(from.Start, from.End - from.Start).Insert(from.Start, words),
        from.Start + words.Length,
        from.Start + words.Length);

    // Passages

    // What makes a line of its own kind when it begins one. A number needs its
    // full stop marked, and the rest their first letter.
    [GeneratedRegex(@"\A(?:(?=[-+#=>|:])|\d{1,9}(?=[.)](?:\s|\z)))")]
    private static partial Regex MarkAtTheStart();

    /// <summary>
    /// Words from somewhere else as a quote, which reads exactly as they did:
    /// whatever markdown would take for a mark is written as a plain sign.
    /// </summary>
    public static string Quote(string words)
    {
        var paragraphs = words.ReplaceLineEndings("\n")
            .Split("\n\n", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(paragraph => paragraph.Replace('\n', ' '))
            .Select(paragraph => MarksInALabel().Replace(paragraph, @"\$0"))
            .Select(paragraph => MarkAtTheStart().Replace(paragraph, @"$0\"));
        return "> " + string.Join("\n>\n> ", paragraphs);
    }

    // Whole lines

    /// <summary>One size smaller at each press, and after the smallest, none.</summary>
    public static SelectedText Heading(SelectedText from)
    {
        var lines = LinesToMark(from);
        var size = LineMark().Match(TextOf(from, lines[0])).Groups["heading"].Length;
        var mark = size >= SmallestHeading ? "" : new string('#', size + 1) + " ";

        return Apply(from, lines.Select(line => Marked(from, line, mark, keepIndent: false)));
    }

    public static SelectedText BulletList(SelectedText from) => List(from, "bullet", _ => "- ");

    public static SelectedText NumberedList(SelectedText from) => List(from, "number", number => $"{number}. ");

    private static SelectedText List(SelectedText from, string kind, Func<int, string> markFor)
    {
        var lines = LinesToMark(from);
        if (lines.All(line => LineMark().Match(TextOf(from, line)).Groups[kind].Success))
            return Apply(from, lines.Select(line => Marked(from, line, "", keepIndent: true)));

        var changes = lines.Select((line, index) => Marked(from, line, markFor(index + 1), keepIndent: true)).ToList();

        // Markdown reads a line straight after a list as part of its last item.
        if (LineAfter(from.Text, lines[^1]) is { } next && !string.IsNullOrWhiteSpace(TextOf(from, next))
            && !LineMark().IsMatch(TextOf(from, next)))
            changes.Add(new(next.Start, 0, NewLineIn(from.Text)));

        return Apply(from, changes);
    }

    // Swaps whatever the line was for what it becomes.
    private static Change Marked(SelectedText from, Line line, string mark, bool keepIndent)
    {
        var words = TextOf(from, line);
        var indent = words.Length - words.TrimStart(' ', '\t').Length;
        var old = Math.Max(indent, LineMark().Match(words).Length);
        var kept = keepIndent ? indent : 0;
        return new(line.Start + kept, old - kept, mark);
    }

    // Empty lines stay empty, unless the cursor is on one: a list can be
    // begun before its first word.
    private static List<Line> LinesToMark(SelectedText from)
    {
        var lines = LinesOf(from);
        var written = lines.Where(line => !string.IsNullOrWhiteSpace(TextOf(from, line))).ToList();
        return written.Count > 0 ? written : [lines[0]];
    }

    // Code

    /// <summary>
    /// Words within a line are marked where they stand. Several lines, or an
    /// empty one, become a block, and a block becomes ordinary text again.
    /// </summary>
    public static SelectedText Code(SelectedText from)
    {
        if (BlockAround(from) is { } block)
            return Unfence(from, block);

        var lines = LinesOf(from);
        return lines.Count > 1 || string.IsNullOrWhiteSpace(TextOf(from, lines[0]))
            ? Fence(from, lines, "")
            : CodeWords(from);
    }

    /// <summary>Marks words within a line as code, and back.</summary>
    public static SelectedText CodeWords(SelectedText from) => Mark(from, "`", run => run == 1);

    /// <summary>
    /// Makes the lines a block of code in a language, or gives the block they
    /// are in that language. Given the one it has, the block is taken away.
    /// </summary>
    /// <param name="language">What to write after the ```, or "" for nothing.</param>
    public static SelectedText CodeBlock(SelectedText from, string language)
    {
        if (BlockAround(from) is not { } block)
            return Fence(from, LinesOf(from), language);
        if (string.Equals(block.Language, language, StringComparison.OrdinalIgnoreCase))
            return Unfence(from, block);

        var (at, old) = (block.Opening.End - block.Written, block.Written);
        return Apply(from, [new(at, old, language)]);
    }

    /// <summary>
    /// The language of the block of code this is in, "" for a block without
    /// one, or null when it is in none.
    /// </summary>
    public static string? BlockLanguage(SelectedText from) => BlockAround(from)?.Language;

    // Written is how much follows the ```: the language and what is after it.
    // Closing is null for a block still open at the end of the text.
    private readonly record struct CodeFence(Line Opening, Line? Closing, string Language, int Written);

    // The block a selection is inside. A cursor may also stand on one of its
    // fences, but a selection that takes in a fence is about more than the block.
    private static CodeFence? BlockAround(SelectedText from)
    {
        CodeFence? open = null;
        var length = 0;

        for (Line? at = LineAt(from.Text, 0); at is { } line; at = LineAfter(from.Text, line))
        {
            var words = TextOf(from, line);
            var fence = FenceLine().Match(words).Groups["fence"];
            if (!fence.Success)
                continue;

            var rest = words[(fence.Index + fence.Length)..];
            if (open is not { } block)
            {
                // Backticks later in the line make it words in a line.
                if (rest.Contains('`'))
                    continue;
                open = new(line, null, rest.Trim().Split(' ', '\t')[0], rest.Length);
                length = fence.Length;
            }
            else if (fence.Length >= length && string.IsNullOrWhiteSpace(rest))
            {
                if (IsIn(block with { Closing = line }))
                    return block with { Closing = line };
                open = null;
            }
        }

        return open is { } last && IsIn(last) ? last : null;

        bool IsIn(CodeFence block) => from.Start == from.End
            ? from.Start >= block.Opening.Start && from.End <= (block.Closing?.End ?? from.Text.Length)
            : from.Start > block.Opening.End && from.End <= (block.Closing?.Start ?? from.Text.Length);
    }

    private static SelectedText Unfence(SelectedText from, CodeFence block)
    {
        var inside = LineAfter(from.Text, block.Opening);
        var changes = new List<Change> { new(block.Opening.Start, (inside?.Start ?? block.Opening.End) - block.Opening.Start, "") };

        if (block.Closing is { } closing)
        {
            // With the line break before it, unless the opening one took that.
            var lastInside = LineBefore(from.Text, closing)!.Value;
            var start = lastInside == block.Opening ? closing.Start : lastInside.End;
            changes.Add(new(start, closing.End - start, ""));
        }

        return Apply(from, changes);
    }

    private static SelectedText Fence(SelectedText from, List<Line> lines, string language)
    {
        var text = from.Text;
        var (first, last) = (lines[0], lines[^1]);

        // Longer than any fence in the code, or that one would end the block.
        var longest = lines.Max(line => FenceLine().Match(TextOf(from, line)).Groups["fence"].Length);
        var fence = new string('`', Math.Max(3, longest + 1));
        var newLine = NewLineIn(text);

        // Not through Apply: with the cursor on an empty line both fences
        // would go in at the same place.
        var opening = fence + language + newLine;
        return new(
            text.Insert(last.End, newLine + fence).Insert(first.Start, opening),
            from.Start + opening.Length,
            from.End + opening.Length);
    }

    // Finding lines. A line's end is before its line break, of either kind.

    private static List<Line> LinesOf(SelectedText from)
    {
        var lines = new List<Line> { LineAt(from.Text, from.Start) };

        // A selection that ends where a line begins has nothing of that line.
        while (LineAfter(from.Text, lines[^1]) is { } next && next.Start < from.End)
            lines.Add(next);

        return lines;
    }

    private static Line LineAt(string text, int place)
    {
        var start = place == 0 ? 0 : text.LastIndexOf('\n', place - 1) + 1;
        var end = text.IndexOf('\n', place);
        if (end < 0)
            end = text.Length;
        else if (end > start && text[end - 1] == '\r')
            end--;

        return new(start, end);
    }

    private static Line? LineBefore(string text, Line line) =>
        line.Start == 0 ? null : LineAt(text, line.Start - 1);

    private static Line? LineAfter(string text, Line line)
    {
        var lineBreak = text.IndexOf('\n', line.End);
        return lineBreak < 0 ? null : LineAt(text, lineBreak + 1);
    }

    private static string TextOf(SelectedText from, Line line) => from.Text[line.Start..line.End];

    private static string NewLineIn(string text) => text.Contains("\r\n") ? "\r\n" : "\n";

    // Making the changes

    /// <summary>
    /// Makes the changes, given from first to last, and keeps the same words
    /// selected, so a second button acts on them too.
    /// </summary>
    private static SelectedText Apply(SelectedText from, IEnumerable<Change> changes)
    {
        var text = new StringBuilder();
        var (start, end) = (from.Start, from.End);
        var done = 0;

        foreach (var (at, remove, insert) in changes)
        {
            text.Append(from.Text, done, at - done).Append(insert);
            done = at + remove;

            if (at <= from.Start)
                start = After(from.Start, at, remove, text.Length);
            // What goes in right after the selection stays out of it.
            if (at < from.End || from.Start == from.End && at == from.End)
                end = After(from.End, at, remove, text.Length);
        }

        text.Append(from.Text, done, from.Text.Length - done);
        return new(text.ToString(), start, end);
    }

    // A place that was removed moves to where the removal was.
    private static int After(int place, int at, int remove, int lengthSoFar) =>
        lengthSoFar + Math.Max(0, place - (at + remove));
}
