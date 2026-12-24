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
/// Giving one entry a source where it is shown, as <see cref="TaggingViewModel"/>
/// does with tags.
/// </summary>
public sealed class SourcingViewModel : ViewModelBase
{
    private readonly Entry _entry;
    private readonly IEntryStore _store;
    private readonly Action _finished;

    internal SourcingViewModel(
        Entry entry, SourcePickerViewModel picker, IEntryStore store, Action finished)
    {
        _entry = entry;
        Picker = picker;
        _store = store;
        _finished = finished;
    }

    public SourcePickerViewModel Picker { get; }

    // Bound to the Save button: it only awaits (ARCHITECTURE).
    public async void Save() => await SaveAsync();

    public async Task SaveAsync()
    {
        var source = Picker.Read();
        if (source == _entry.Source)
        {
            _finished();
            return;
        }

        _entry.SetSource(source);

        // Closed before the save, like tagging: a double click finds nothing
        // left to save.
        _finished();
        await _store.UpdateAsync(_entry);
    }

    public void Cancel() => _finished();
}
