// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.RegularExpressions;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What a button of the symbol panel does to the text: it writes the LaTeX a
/// person would have typed (DESIGN §9), dollar signs and "\ce{…}" included where
/// they are missing. Like <see cref="Formatting"/>, functions from a text to a
/// text.
/// </summary>
public static partial class FormulaWriting
{
    private const string Chemistry = @"\ce{";

    // What stands on both sides of a blank that has another blank before it.
    private readonly record struct Surroundings(string Before, string After);

    // The first blank needs no finding: the cursor is put there. In "\ce{…}"
    // whatever ends with a blank is followed by its brace.
    private static readonly Surroundings[] LaterBlanks =
    [
        .. SymbolGroup.All.SelectMany(group => group.Symbols)
            .SelectMany(symbol =>
            {
                var parts = symbol.Latex.Split(Symbol.Blank);
                return Enumerable.Range(1, Math.Max(0, parts.Length - 2))
                    .Select(blank => new Surroundings(parts[blank], parts[blank + 1] == "" ? "}" : parts[blank + 1]));
            })
            .Distinct(),
    ];

    [GeneratedRegex(@"\\[A-Za-z]+\z")]
    private static partial Regex EndsWithCommand();

    /// <summary>
    /// What is selected fills the first blank, and the cursor goes to the first
    /// that is left. Without blanks the symbol takes the place of the selection.
    /// </summary>
    public static SelectedText Insert(SelectedText from, Symbol symbol)
    {
        ArgumentNullException.ThrowIfNull(symbol);

        var text = from.Text;
        var place = FormulaPlace.At(text, from.End);
        // A constant is one thing in a text box, so nothing is written into it.
        if (place is { IsClosed: true } known && Constant.WithLatex(text[known.Start..known.End]) is not null)
            place = null;
        var (start, end) = Taken(from, place);
        var selected = text[start..end];

        var isInChemistry = place is { } around && IsInChemistry(text[around.Start..start]);
        var latex = symbol.IsChemistry && !isInChemistry ? $"{Chemistry}{symbol.Latex}}}" : symbol.Latex;

        var parts = latex.Split(Symbol.Blank);
        // "x" and then a power: the x is what is raised.
        var isFirstFilled = selected != "" || parts[0] == "" && place is { } formula && EndsWithTerm(text[formula.Start..start]);

        string written;
        int cursor;
        if (parts.Length == 1)
        {
            written = latex;
            cursor = written.Length;
        }
        else
        {
            written = parts[0] + selected + string.Concat(parts[1..]);
            cursor = !isFirstFilled ? parts[0].Length
                : parts.Length > 2 ? parts[0].Length + selected.Length + parts[1].Length
                : written.Length;
        }

        var next = end < text.Length ? text[end] : '\n';
        if (place is not null)
        {
            if (char.IsAsciiLetter(next) && EndsWithCommand().IsMatch(written))
            {
                cursor += cursor == written.Length ? 1 : 0;
                written += " ";
            }
        }
        else
        {
            var marks = symbol.HasRows && IsLineEmpty(text, start) ? "$$" : "$";
            // A dollar sign beside these, or a digit after, and it is no formula.
            var before = start > 0 && text[start - 1] == '$' ? " " : "";
            var after = next == '$' || char.IsAsciiDigit(next) ? " " : "";
            written = before + marks + written + marks + after;
            cursor += before.Length + marks.Length;
        }

        return new(text.Remove(start, end - start).Insert(start, written), start + cursor, start + cursor);
    }

    /// <summary>
    /// Writes a constant after the cursor: its value alone within a formula,
    /// and anywhere else a formula of its own that says what it is.
    /// </summary>
    public static SelectedText Insert(SelectedText from, Constant constant, bool isRounded)
    {
        ArgumentNullException.ThrowIfNull(constant);

        var (text, at) = (from.Text, from.End);
        // Right beside a formula is not in it.
        var isInside = FormulaPlace.At(text, at) is { } place && at >= place.Start && at <= place.End;
        var written = isInside
            ? isRounded ? constant.RoundedValue : constant.FullValue
            : $"${(isRounded ? constant.Rounded : constant.Full)}$";

        if (!isInside)
        {
            if (at > 0 && (char.IsLetterOrDigit(text[at - 1]) || text[at - 1] == '$'))
                written = " " + written;
            if (at < text.Length && (char.IsLetterOrDigit(text[at]) || text[at] == '$'))
                written += " ";
        }

        return new(text.Insert(at, written), at + written.Length, at + written.Length);
    }

    /// <summary>
    /// The cursor at the next blank of the formula it is in, or after the
    /// formula when none is left. Null outside a formula.
    /// </summary>
    public static SelectedText? ToNextBlank(SelectedText from)
    {
        var text = from.Text;
        if (FormulaPlace.At(text, from.End) is not { } place || from.End < place.Start || from.End > place.End)
            return null;

        for (var at = from.End + 1; at <= place.End; at++)
        {
            var (before, after) = (text[place.Start..at], text[at..place.End]);
            if (LaterBlanks.Any(blank => before.EndsWith(blank.Before, StringComparison.Ordinal)
                && after.StartsWith(blank.After, StringComparison.Ordinal)))
                return new(text, at, at);
        }

        return place.IsClosed ? new(text, place.Close, place.Close) : null;
    }

    /// <summary>
    /// True when a letter typed at the cursor would become part of the command
    /// before it: "\alpha" and then "x" must not make "\alphax". Also for a
    /// digit right after a formula, which markdown would then read as a price.
    /// </summary>
    public static bool NeedsSpace(SelectedText at, string typed)
    {
        if (typed.Length == 0)
            return false;

        return char.IsAsciiLetter(typed[0])
            ? EndsWithCommand().IsMatch(at.Text[..at.Start])
            : char.IsAsciiDigit(typed[0]) && at.Start > 0 && at.Text[at.Start - 1] == '$'
                && !(FormulaPlace.At(at.Text, at.Start) is { } place && at.Start >= place.Start && at.Start <= place.End);
    }

    // The part of the selection a formula can take: within one formula, or
    // plain words on one line. Of anything else nothing is replaced, and the
    // symbol goes after it.
    private static (int Start, int End) Taken(SelectedText from, FormulaPlace? place)
    {
        var (text, start, end) = from;
        if (start < end && FormulaPlace.At(text, start)?.Open != place?.Open)
            start = end;
        else if (place is null && text.AsSpan(start, end - start).ContainsAny('$', '\n'))
            start = end;

        if (place is { } formula)
        {
            start = Math.Clamp(start, formula.Start, formula.End);
            end = Math.Clamp(end, formula.Start, formula.End);
        }

        while (start < end && char.IsWhiteSpace(text[start]))
            start++;
        while (end > start && char.IsWhiteSpace(text[end - 1]))
            end--;
        return (start, end);
    }

    private static bool IsInChemistry(string before)
    {
        var from = before.LastIndexOf(Chemistry, StringComparison.Ordinal);
        if (from < 0)
            return false;

        var depth = 1;
        foreach (var sign in before.AsSpan(from + Chemistry.Length))
            depth += sign switch { '{' => 1, '}' => -1, _ => 0 };
        return depth > 0;
    }

    // Something a power can be put on, or an arrow can start from.
    private static bool EndsWithTerm(string before)
    {
        var written = before.TrimEnd();
        return written != "" && !"{[(&+-=<>,^_".Contains(written[^1])
            && !written.EndsWith(@"\\", StringComparison.Ordinal);
    }

    private static bool IsLineEmpty(string text, int place)
    {
        var start = place == 0 ? 0 : text.LastIndexOf('\n', place - 1) + 1;
        var end = text.IndexOf('\n', place);
        return string.IsNullOrWhiteSpace(text[start..(end < 0 ? text.Length : end)]);
    }
}
