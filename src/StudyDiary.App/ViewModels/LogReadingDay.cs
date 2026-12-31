// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>One day in the book: everything written on it, and the way to it on the log's own page.</summary>
public sealed class LogReadingDay
{
    private readonly Action _open;

    internal LogReadingDay(
        DateOnly day,
        ImmutableArray<LogPostText> posts,
        ImmutableArray<UnfoldingEntryRow> entries,
        bool hasBookmark,
        Action open)
    {
        Day = day;
        Posts = posts;
        Entries = entries;
        HasBookmark = hasBookmark;
        _open = open;
    }

    internal DateOnly Day { get; }

    /// <summary>Such as "Tuesday 22". The month is on the page too.</summary>
    public string Heading => TimeText.DayOfMonth(Day);

    public ImmutableArray<LogPostText> Posts { get; }

    /// <summary>What was written in the diary that day.</summary>
    public ImmutableArray<UnfoldingEntryRow> Entries { get; }

    public bool HasEntries => !Entries.IsEmpty;

    /// <summary>Such as "Two things learned".</summary>
    public string LearnedText => $"{CountText.Things(Entries.Length)} learned";

    /// <summary>Over those things, such as "What you learned on 22 December 2026".</summary>
    public string LearnedHeading => $"What you learned on {TimeText.ShortDay(Day)}";

    /// <summary>Whether the book was opened here.</summary>
    public bool HasBookmark { get; }

    /// <summary>Shows the day on the log's page, where it can be edited.</summary>
    public void Open() => _open();
}
