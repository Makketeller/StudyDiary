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
/// Changing one entry's tags where it is shown, in the list or mid-review
/// (DESIGN §10). Works on its own line of text, so the entry is untouched
/// until it is saved. Whoever made it learns through <c>finished</c> that
/// it is over, saved or not.
/// </summary>
public sealed class TaggingViewModel : ViewModelBase
{
    private readonly Entry _entry;
    private readonly IEntryStore _store;
    private readonly Action _finished;

    private string _tags;

    internal TaggingViewModel(Entry entry, IEntryStore store, Action finished)
    {
        _entry = entry;
        _store = store;
        _finished = finished;

        // Ends in a space, so the next word typed is a tag of its own.
        _tags = entry.Tags.IsEmpty ? "" : TagText.Write(entry.Tags) + " ";
    }

    /// <summary>The tags as typed, on one line.</summary>
    public string Tags
    {
        get => _tags;
        set => SetField(ref _tags, value);
    }

    // Bound to the Save button: it only awaits (ARCHITECTURE).
    public async void Save() => await SaveAsync();

    public async Task SaveAsync()
    {
        var tags = TagText.Read(Tags);

        // Compared as text, since tags compare without capitals and a
        // change of capitals is still a change.
        if (TagText.Write(tags) == TagText.Write(_entry.Tags))
        {
            _finished();
            return;
        }

        _entry.SetTags(tags);

        // Closed before the save, like editing: a double click finds
        // nothing left to save.
        _finished();
        await _store.UpdateAsync(_entry);
    }

    public void Cancel() => _finished();
}
