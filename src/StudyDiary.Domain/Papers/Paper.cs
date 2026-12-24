// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Domain.Papers;

/// <summary>
/// Something the user reads and writes entries from: a title, with a PDF and
/// BibTeX when there are any (DESIGN §9). Not an entry: it has no box, and
/// nothing ever asks for it in review.
/// </summary>
public sealed class Paper
{
    public Guid Id { get; }

    /// <summary>May hold formulas, as an entry's title may.</summary>
    public string Title { get; private set; }

    /// <summary>As it was pasted, or null for none.</summary>
    public string? BibTeX { get; private set; }

    public PdfFile? Pdf { get; private set; }

    public DateTimeOffset AddedAt { get; }

    /// <summary>
    /// What the BibTeX says, or null without any that can be read. Worked out
    /// and never stored, so the two cannot disagree.
    /// </summary>
    public BibTeXReference? Reference { get; private set; }

    /// <summary>
    /// Rebuilds a paper that already exists, e.g. when loading from storage.
    /// To add a new one, use <see cref="Create"/>.
    /// </summary>
    public Paper(Guid id, string title, string? bibTeX, PdfFile? pdf, DateTimeOffset addedAt)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("A paper needs an id.", nameof(id));

        RequireTitle(title);

        Id = id;
        Title = title;
        BibTeX = bibTeX;
        Pdf = pdf;
        AddedAt = addedAt;
        Reference = ReferenceIn(bibTeX);
    }

    /// <summary>A newly added paper with a fresh id.</summary>
    public static Paper Create(string title, string? bibTeX, PdfFile? pdf, DateTimeOffset addedAt) =>
        new(Guid.NewGuid(), title, bibTeX, pdf, addedAt);

    /// <summary>
    /// What an entry calls its source, such as "Author 2024": the first
    /// author's family name and the year. Without an author, the title.
    /// </summary>
    public string ShortName =>
        Reference is { Authors: [var first, ..] } reference
            ? $"{first.Last} {reference.Year}".TrimEnd()
            : Title;

    /// <summary>
    /// Enough to find the paper again without this app, such as "Author 2024,
    /// Edge transport in a two-dimensional electron gas".
    /// </summary>
    public string FullName => ShortName == Title ? Title : $"{ShortName}, {Title}";

    public void Edit(string title, string? bibTeX, PdfFile? pdf)
    {
        RequireTitle(title);

        Title = title;
        BibTeX = bibTeX;
        Pdf = pdf;
        Reference = ReferenceIn(bibTeX);
    }

    private static BibTeXReference? ReferenceIn(string? bibTeX) =>
        bibTeX is null ? null : BibTeXReference.Read(bibTeX);

    // One rule with two ways in, the constructor and Edit.
    private static void RequireTitle(string title) =>
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
}
