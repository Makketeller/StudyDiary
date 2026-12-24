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
/// A deleted entry that a copy still holds. It keeps its row once it is back:
/// a row that went would put the next one's button under a double click.
/// </summary>
public sealed class LostEntryRow : ViewModelBase
{
    private readonly LostEntryOffer _offer;
    private readonly Action<LostEntryOffer> _broughtBack;
    private readonly EntryRow _words;
    private bool _isBack;

    internal LostEntryRow(LostEntryOffer offer, string copyWhen, Action<LostEntryOffer> broughtBack)
    {
        _offer = offer;
        _broughtBack = broughtBack;
        _words = new EntryRow(offer.Entry, dayHeading: null);
        Origin = $"Written {TimeText.ShortDay(offer.Entry.CreatedOn)}, in the copy from {copyWhen}";
    }

    public Entry Entry => _offer.Entry;

    public ImmutableArray<TextPiece> Headline => _words.Headline;

    public ImmutableArray<TextPiece> Preview => _words.Preview;

    /// <summary>When it was written, and the copy it was found in.</summary>
    public string Origin { get; }

    public bool IsBack
    {
        get => _isBack;
        private set => SetField(ref _isBack, value);
    }

    // Bound to the row's button: it only awaits (ARCHITECTURE).
    public async void BringBack() => await BringBackAsync();

    public async Task BringBackAsync()
    {
        // Set before the save, so a double click cannot bring it back twice.
        // A save that fails here is a failed save like any other, and is not
        // caught (ARCHITECTURE).
        if (IsBack)
            return;

        IsBack = true;
        await _offer.BringBack();
        _broughtBack(_offer);
    }
}
