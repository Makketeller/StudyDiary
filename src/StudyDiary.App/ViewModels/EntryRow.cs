// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// An entry as the diary shows it, in the list and on the page. An entry
/// announces no changes, so a changed one gets a new row (ARCHITECTURE).
/// </summary>
public sealed class EntryRow
{
    internal EntryRow(Entry entry, string? dayHeading)
    {
        Entry = entry;
        DayHeading = dayHeading;

        // An entry with no title is listed by its own first words.
        Headline = OnLines(HasTitle ? LinesOf(entry.Title) : LinesOf(entry.Body).Take(1));
        Preview = LinesOf(entry.Body).Skip(HasTitle ? 0 : 1).FirstOrDefault([]);
    }

    // Text that is only marks, such as "---", has no words and is listed as
    // typed.
    private static IEnumerable<ImmutableArray<TextPiece>> LinesOf(string text) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : MarkdownReader.Lines(text).DefaultIfEmpty([new TextPiece(text.Trim())]);

    private static ImmutableArray<TextPiece> OnLines(IEnumerable<ImmutableArray<TextPiece>> lines) =>
        [.. lines.SelectMany((line, i) => i == 0 ? line : line.Insert(0, new TextPiece("\n")))];

    public Entry Entry { get; }

    /// <summary>
    /// The day, on the first entry of each day, or null: the list is one list
    /// with headings in it, so one entry is selected in all of it.
    /// </summary>
    public string? DayHeading { get; }

    public ImmutableArray<TextPiece> Headline { get; }

    /// <summary>One line of what follows the headline. May be empty.</summary>
    public ImmutableArray<TextPiece> Preview { get; }

    public string Day => TimeText.Day(Entry.CreatedOn);

    public bool HasTitle => !string.IsNullOrWhiteSpace(Entry.Title);

    public bool HasBody => !string.IsNullOrWhiteSpace(Entry.Body);

    public string Title => Entry.Title;

    public string Body => Entry.Body;

    public ImmutableArray<Tag> Tags => Entry.Tags;
}
