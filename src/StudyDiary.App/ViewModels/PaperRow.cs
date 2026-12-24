// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A paper as the Papers screen shows it, in the list and on its page. Like an
/// entry it announces no changes, so a changed one gets a new row.
/// </summary>
public sealed class PaperRow
{
    internal PaperRow(Paper paper)
    {
        Paper = paper;
        Headline = MarkdownReader.FirstLine(paper.Title);
        About = PaperText.Short(paper.Reference);
        Details = PaperText.Full(paper.Reference);
    }

    public Paper Paper { get; }

    /// <summary>The title in one line, for the list.</summary>
    public ImmutableArray<TextPiece> Headline { get; }

    /// <summary>Its first authors and year. May be empty.</summary>
    public string About { get; }

    /// <summary>Its authors, journal and year. May be empty.</summary>
    public string Details { get; }

    public string Title => Paper.Title;

    public string? BibTeX => Paper.BibTeX;

    public bool HasBibTeX => Paper.BibTeX is not null;

    public bool HasPdf => Paper.Pdf is not null;

    // Every word somewhere in what is known about it, as the filter does.
    internal bool Matches(IEnumerable<string> words) => words.All(word =>
        $"{Paper.Title} {Details} {string.Join(' ', Paper.Reference?.Authors ?? [])}"
            .Contains(word, StringComparison.OrdinalIgnoreCase));
}
