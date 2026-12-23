// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>One part of a paragraph: what one column has of it.</summary>
internal sealed record ParagraphPart(int Page, PageText Text, TextRange Range);

/// <summary>
/// Follows a paragraph from the end of a column to the next one, or to the
/// next page. A part belongs to another when the first stops in the middle of
/// a sentence and the other begins like no new paragraph does.
/// </summary>
internal sealed class WholeParagraph(int pageCount, Func<int, Task<PageText>> read)
{
    // How far a paragraph is followed, and over how many pages of figures.
    private const int MostParts = 5;
    private const int MostPagesOn = 3;

    /// <summary>Its parts in order, the one with the letter among them.</summary>
    public async Task<ImmutableArray<ParagraphPart>> FindAsync(int page, PageText text, int letter)
    {
        var picked = new ParagraphPart(page, text, text.ParagraphAt(letter));
        var parts = ImmutableArray.Create(picked);
        while (parts.Length < MostParts && await BeforeAsync(parts[0]) is { } before)
            parts = parts.Insert(0, before);
        while (parts.Length < MostParts && await AfterAsync(parts[^1]) is { } after)
            parts = parts.Add(after);

        return parts;
    }

    private async Task<ParagraphPart?> AfterAsync(ParagraphPart part)
    {
        var (page, text, range) = part;
        if (!text.BreaksOff(range))
            return null;

        if (text.TextAfter(range) is { } next)
            return text.CanGoOn(next) ? part with { Range = next } : null;

        var size = text.SizeOf(range);
        for (var on = page + 1; on <= Math.Min(page + MostPagesOn, pageCount); on++)
        {
            var other = await read(on);
            if (other.FirstText(size) is { } first)
                return other.CanGoOn(first) ? new(on, other, first) : null;
        }

        return null;
    }

    // What leads to this part, asked of the parts it could be.
    private async Task<ParagraphPart?> BeforeAsync(ParagraphPart part)
    {
        var (page, text, range) = part;
        if (!text.CanGoOn(range))
            return null;

        var before = text.TextBefore(range) is { } previous ? part with { Range = previous } : null;
        for (var back = page - 1; before is null && back >= Math.Max(1, page - MostPagesOn); back--)
        {
            var other = await read(back);
            if (other.LastText(text.SizeOf(range)) is { } last)
                before = new(back, other, last);
        }

        return before is not null && await AfterAsync(before) == part ? before : null;
    }

    /// <summary>The parts as one text, with a word broken between two made whole.</summary>
    public static string Read(ImmutableArray<ParagraphPart> parts)
    {
        var text = "";
        foreach (var part in parts)
        {
            var next = part.Text.Read(part.Range);
            text = text.Length == 0 ? next
                : text.EndsWith('-') ? (next.Length > 0 && char.IsLower(next[0]) ? text[..^1] : text) + next
                : $"{text} {next}";
        }

        return text;
    }
}
