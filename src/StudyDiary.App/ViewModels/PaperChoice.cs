// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// One of the papers to choose from, for an entry's source or for the filter.
/// </summary>
/// <param name="Paper">Null for a choice that is no paper in the diary.</param>
/// <param name="Name">Such as "Author 2024", or what the choice means.</param>
/// <param name="Title">Null when the name is the title.</param>
public sealed record PaperChoice(Paper? Paper, string Name, string? Title = null)
{
    public static PaperChoice For(Paper paper)
    {
        ArgumentNullException.ThrowIfNull(paper);

        return new(
            paper,
            MarkdownReader.PlainFirstLine(paper.ShortName),
            paper.ShortName == paper.Title ? null : MarkdownReader.PlainFirstLine(paper.Title));
    }

    // What typing in an open list of choices goes by.
    public override string ToString() => $"{Name} {Title}".TrimEnd();
}
