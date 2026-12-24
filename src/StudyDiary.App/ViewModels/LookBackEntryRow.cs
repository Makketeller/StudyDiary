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
/// An entry on the "Look back" page, as a line that unfolds where it stands:
/// reading it does not lead away from the day.
/// </summary>
public sealed class LookBackEntryRow : ViewModelBase
{
    private readonly EntryRow _row;
    private readonly Action _openInDiary;
    private bool _isOpen;

    /// <param name="note">What stands at the end of the line.</param>
    internal LookBackEntryRow(Entry entry, string note, Action openInDiary)
    {
        _row = new EntryRow(entry, dayHeading: null);
        Title = entry.Title;
        Body = entry.Body;
        Note = note;
        _openInDiary = openInDiary;
    }

    internal Entry Entry => _row.Entry;

    public ImmutableArray<TextPiece> Headline => _row.Headline;

    public string Note { get; }

    public string Title { get; }

    public string Body { get; }

    /// <summary>
    /// True when the line shows less than the title is, such as an image by its
    /// name only.
    /// </summary>
    public bool RepeatsTitle => _row.HasTitle && Title.Trim() != string.Concat(Headline.Select(piece => piece.Text));

    public bool HasBody => _row.HasBody;

    public bool IsOpen
    {
        get => _isOpen;
        private set => SetField(ref _isOpen, value);
    }

    /// <summary>False once the entry has been changed since the other row.</summary>
    internal bool ShowsTheSameAs(LookBackEntryRow other) =>
        Entry == other.Entry && Title == other.Title && Body == other.Body && Note == other.Note;

    public void Toggle() => IsOpen = !IsOpen;

    public void OpenInDiary() => _openInDiary();
}
