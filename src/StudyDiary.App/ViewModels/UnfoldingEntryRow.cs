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
/// An entry as a line that unfolds where it stands, on "Look back" and where
/// the log is read: reading it does not lead away from the day.
/// </summary>
public sealed class UnfoldingEntryRow : ViewModelBase
{
    private readonly EntryRow _row;
    private readonly Action _openInDiary;
    private bool _isOpen;

    /// <param name="note">What stands at the end of the line.</param>
    internal UnfoldingEntryRow(Entry entry, string note, Action openInDiary)
    {
        _row = new EntryRow(entry, dayHeading: null);
        Title = entry.Title;
        Body = entry.Body;
        Note = note;
        _openInDiary = openInDiary;
    }

    /// <summary>The line for an entry under the day it was written on.</summary>
    internal static UnfoldingEntryRow OnItsDay(Entry entry, Action openInDiary) =>
        new(entry, TagText.Show(entry.Tags), openInDiary);

    /// <summary>
    /// The new rows, with the old one kept wherever it shows the same, and the
    /// old array when they all do: drawing an image again loses the place on the
    /// page. An entry announces no changes, so a changed one gets a new row
    /// (ARCHITECTURE), unfolded if the old one was.
    /// </summary>
    internal static ImmutableArray<UnfoldingEntryRow> Updated(
        ImmutableArray<UnfoldingEntryRow> before, ImmutableArray<UnfoldingEntryRow> rows)
    {
        ImmutableArray<UnfoldingEntryRow> updated = [.. rows.Select(row => UpdatedRow(before, row))];
        return updated.SequenceEqual(before) ? before : updated;
    }

    private static UnfoldingEntryRow UpdatedRow(ImmutableArray<UnfoldingEntryRow> before, UnfoldingEntryRow row)
    {
        var old = before.FirstOrDefault(old => old.Entry == row.Entry);
        if (old is not null && old.ShowsTheSameAs(row))
            return old;

        if (old is { IsOpen: true })
            row.Toggle();
        return row;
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
    internal bool ShowsTheSameAs(UnfoldingEntryRow other) =>
        Entry == other.Entry && Title == other.Title && Body == other.Body && Note == other.Note;

    public void Toggle() => IsOpen = !IsOpen;

    public void OpenInDiary() => _openInDiary();
}
