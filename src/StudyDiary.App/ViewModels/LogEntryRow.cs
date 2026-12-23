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
/// An entry written on the day the daily log shows, as a line that opens it.
/// </summary>
public sealed class LogEntryRow
{
    private readonly Action _open;

    internal LogEntryRow(Entry entry, Action open)
    {
        Headline = new EntryRow(entry, dayHeading: null).Headline;
        Tags = string.Join(' ', entry.Tags.Select(tag => $"#{tag.Name}"));
        _open = open;
    }

    public ImmutableArray<TextPiece> Headline { get; }

    public string Tags { get; }

    public void Open() => _open();
}
