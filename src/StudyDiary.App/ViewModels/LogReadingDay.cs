// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// One day in the log as it is read back: everything written on it, and the
/// way to it on the log's own page.
/// </summary>
public sealed class LogReadingDay : ViewModelBase
{
    private readonly Action _open;
    private ImmutableArray<LogPostText> _posts;
    private ImmutableArray<UnfoldingEntryRow> _entries = [];

    internal LogReadingDay(DateOnly day, ImmutableArray<LogPostText> posts, Action open)
    {
        Day = day;
        _posts = posts;
        _open = open;
    }

    internal DateOnly Day { get; }

    /// <summary>Such as "Tuesday 22 December 2026".</summary>
    public string Heading => TimeText.Day(Day);

    public ImmutableArray<LogPostText> Posts
    {
        get => _posts;
        internal set
        {
            _posts = value;
            OnPropertyChanged(nameof(Posts));
        }
    }

    /// <summary>
    /// What was written in the diary that day. A line that is unfolded stays so
    /// when they are brought up to date, and what did not change is not
    /// announced.
    /// </summary>
    public ImmutableArray<UnfoldingEntryRow> Entries
    {
        get => _entries;
        internal set
        {
            var updated = UnfoldingEntryRow.Updated(_entries, value);
            if (updated == _entries)
                return;

            _entries = updated;
            OnPropertyChanged(nameof(Entries));
            OnPropertyChanged(nameof(HasEntries));
        }
    }

    public bool HasEntries => !Entries.IsEmpty;

    /// <summary>Shows the day on the log's page, where it can be edited.</summary>
    public void Open() => _open();
}
