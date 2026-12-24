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

/// <summary>An entry written from a paper, as a line that opens it.</summary>
public sealed class PaperEntryRow
{
    private readonly Action _open;

    internal PaperEntryRow(Entry entry, Action open)
    {
        Headline = new EntryRow(entry, dayHeading: null).Headline;
        Page = entry.Source?.Page is { } page ? $"p. {page}" : "";
        _open = open;
    }

    public ImmutableArray<TextPiece> Headline { get; }

    /// <summary>Such as "p. 3", or empty for no page.</summary>
    public string Page { get; }

    public void Open() => _open();
}
