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
        Note = note;
        _openInDiary = openInDiary;
    }

    /// <summary>The line for an entry under the day it was written on.</summary>
    internal static UnfoldingEntryRow OnItsDay(Entry entry, Action openInDiary) =>
        new(entry, TagText.Show(entry.Tags), openInDiary);

    /// <summary>
    /// Unfolds those of the new rows whose entry was unfolded before. An entry
    /// announces no changes, so its row is made anew (ARCHITECTURE).
    /// </summary>
    internal static ImmutableArray<UnfoldingEntryRow> UnfoldedAs(
        ImmutableArray<UnfoldingEntryRow> before, ImmutableArray<UnfoldingEntryRow> rows)
    {
        foreach (var row in rows)
        {
            if (before.Any(old => old.Entry == row.Entry && old.IsOpen))
                row.Toggle();
        }

        return rows;
    }

    internal Entry Entry => _row.Entry;

    public ImmutableArray<TextPiece> Headline => _row.Headline;

    public string Note { get; }

    public string Title => _row.Title;

    public string Body => _row.Body;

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

    public void Toggle() => IsOpen = !IsOpen;

    public void OpenInDiary() => _openInDiary();
}
