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
/// Where a formula is in a text: its LaTeX from <paramref name="Start"/> up to
/// <paramref name="End"/>, and with its dollar signs from <paramref name="Open"/>
/// up to <paramref name="Close"/>.
/// </summary>
public readonly partial record struct FormulaPlace(int Open, int Start, int End, int Close)
{
    // "$5", "$5 and" and "$HOME`": a dollar sign that begins no formula.
    [GeneratedRegex(@"^\d[\d.,]*(\s+$|.*(?<![\\A-Za-z])[A-Za-z]{2})|`")]
    private static partial Regex Money();

    /// <summary>False while its last dollar signs are still to be typed.</summary>
    public bool IsClosed => Close > End;

    /// <summary>
    /// The formula the cursor is in or right beside, or null. One that is only
    /// begun counts too: whoever typed its first dollar sign means to go on.
    /// </summary>
    public static FormulaPlace? At(string text, int cursor)
    {
        var from = 0;
        foreach (var place in MarkdownReader.FormulasIn(text))
        {
            if (place.Open <= cursor && cursor <= place.Close)
                return place;
            if (place.Close < cursor)
                from = Math.Max(from, place.Close);
        }

        return Begun(text, Math.Max(from, StartOfParagraph(text, cursor)), cursor);
    }

    private static FormulaPlace? Begun(string text, int from, int cursor)
    {
        var (open, marks) = (-1, 0);
        for (var at = from; at < cursor; at++)
        {
            if (text[at] == '\\')
                at++;
            else if (text[at] == '$')
            {
                (open, marks) = (at, at + 1 < cursor && text[at + 1] == '$' ? 2 : 1);
                at += marks - 1;
            }
        }

        if (open < 0)
            return null;

        var written = text[(open + marks)..cursor];
        if (marks == 1 && (written.Contains('\n') || Money().IsMatch(written)
            || (written == "" ? open > 0 && char.IsDigit(text[open - 1]) : char.IsWhiteSpace(written[0]))))
            return null;

        var limit = marks == 1 ? EndOfLine(text, cursor) : EndOfParagraph(text, cursor);
        var end = cursor;
        while (end < limit && text[end] != '$')
            end += text[end] == '\\' ? 2 : 1;

        var isClosed = end + marks <= limit && text[end] == '$' && text[end + marks - 1] == '$';
        return isClosed
            ? new(open, open + marks, end, end + marks)
            : new(open, open + marks, cursor, cursor);
    }

    private static int EndOfLine(string text, int from)
    {
        var end = text.IndexOf('\n', from);
        return end < 0 ? text.Length : end;
    }

    private static int StartOfParagraph(string text, int cursor)
    {
        var start = cursor;
        while (start > 0)
        {
            var line = text.LastIndexOf('\n', start - 1) + 1;
            if (start < cursor && string.IsNullOrWhiteSpace(text[line..start]))
                break;
            if (line == 0)
                return 0;
            start = line - 1;
        }

        return start;
    }

    private static int EndOfParagraph(string text, int cursor)
    {
        var end = EndOfLine(text, cursor);
        while (end < text.Length)
        {
            var next = EndOfLine(text, end + 1);
            if (string.IsNullOrWhiteSpace(text[(end + 1)..next]))
                break;
            end = next;
        }

        return end;
    }
}
