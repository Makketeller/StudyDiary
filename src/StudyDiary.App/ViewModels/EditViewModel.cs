// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Editing one entry's words (DESIGN §2). Works on its own copies of the
/// title and body, so the entry is untouched until they are saved. Made by
/// the diary, which learns through <c>finished</c> that the edit is over,
/// saved or not.
/// </summary>
public sealed class EditViewModel : ViewModelBase
{
    private readonly Entry _entry;
    private readonly IEntryStore _store;
    private readonly TimeProvider _clock;
    private readonly Action _finished;

    private string _title;
    private string _body;

    internal EditViewModel(Entry entry, IEntryStore store, TimeProvider clock, Action finished)
    {
        _entry = entry;
        _store = store;
        _clock = clock;
        _finished = finished;
        _title = entry.Title;
        _body = entry.Body;
    }

    public string Title
    {
        get => _title;
        set
        {
            if (SetField(ref _title, value))
                OnPropertyChanged(nameof(CanSave));
        }
    }

    public string Body
    {
        get => _body;
        set
        {
            if (SetField(ref _body, value))
                OnPropertyChanged(nameof(CanSave));
        }
    }

    public bool CanSave => !Entry.IsBlank(Title, Body);

    // Bound to the Save button: it only awaits (ARCHITECTURE).
    public async void Save() => await SaveAsync();

    public async Task SaveAsync()
    {
        // Nothing changed, so nothing was edited: no write, no new date.
        if (Title == _entry.Title && Body == _entry.Body)
        {
            _finished();
            return;
        }

        _entry.Edit(Title, Body, _clock.GetLocalNow());

        // Closed before the save, like adding and deleting: a double click
        // finds nothing left to save.
        _finished();
        await _store.UpdateAsync(_entry);
    }

    public void Cancel() => _finished();
}
