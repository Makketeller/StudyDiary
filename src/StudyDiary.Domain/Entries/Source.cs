// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Domain.Entries;

/// <summary>
/// The paper an entry came from, and the page (DESIGN §9). An attribute like a
/// tag, and like one never read by scheduling (DESIGN §2).
/// </summary>
public sealed record Source
{
    private Source(Guid? paperId, string? paperName, int? page, bool isAnswer)
    {
        if (page < 1)
            throw new ArgumentOutOfRangeException(nameof(page), page, "Pages are counted from 1.");

        PaperId = paperId;
        PaperName = paperName;
        Page = page;
        IsAnswer = isAnswer;
    }

    /// <summary>The paper, or null once it is deleted.</summary>
    public Guid? PaperId { get; }

    /// <summary>What a deleted paper was called, or null while it is there to ask.</summary>
    public string? PaperName { get; }

    /// <summary>Counted from 1, as a PDF viewer does, or null for the whole paper.</summary>
    public int? Page { get; }

    /// <summary>
    /// True for the entry that answers the one question every paper has
    /// (DESIGN §9).
    /// </summary>
    public bool IsAnswer { get; }

    public static Source From(Guid paperId, int? page = null, bool isAnswer = false) =>
        paperId == Guid.Empty
            ? throw new ArgumentException("A paper's id is never empty.", nameof(paperId))
            : new(paperId, paperName: null, page, isAnswer);

    public static Source FromDeleted(string paperName, int? page = null, bool isAnswer = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(paperName);
        return new(paperId: null, paperName, page, isAnswer);
    }

    /// <summary>
    /// The same source once its paper is deleted: the link goes, and the name
    /// and page stay.
    /// </summary>
    public Source WithoutLink(string paperName) => FromDeleted(paperName, Page, IsAnswer);
}
