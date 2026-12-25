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
/// Editing one entry's words, tags and source (DESIGN §2, §10). Made by the diary,
/// which learns through <c>finished</c> that the edit is over, saved or not.
/// </summary>
public sealed class EditViewModel : WritingViewModel
{
    private readonly Entry _entry;
    private readonly IEntryStore _store;
    private readonly TimeProvider _clock;
    private readonly Action _finished;

    internal EditViewModel(
        Entry entry, IEntryStore store, IFilePicker files, TimeProvider clock,
        SourcePickerViewModel source, WritingPanels panels, Action finished)
        : base(
            store.Attachments, files, entry.Title, entry.Body, TagText.Write(entry.Tags), source, panels)
    {
        _entry = entry;
        _store = store;
        _clock = clock;
        _finished = finished;
    }

    public override async Task SaveAsync()
    {
        var tags = TagText.Read(Tags);
        var wordsChanged = Title != _entry.Title || Body != _entry.Body;
        // Compared as text, since tags compare without capitals and a
        // change of capitals is still a change.
        var tagsChanged = TagText.Write(tags) != TagText.Write(_entry.Tags);
        var source = Source.Read();
        var sourceChanged = source != _entry.Source;

        // Nothing changed, so nothing is written.
        if (!wordsChanged && !tagsChanged && !sourceChanged)
        {
            _finished();
            return;
        }

        // Only new words are an edit with a date (DESIGN §10).
        if (wordsChanged)
            _entry.Edit(Title, Body, _clock.GetLocalNow());

        if (tagsChanged)
            _entry.SetTags(tags);

        if (sourceChanged)
            _entry.SetSource(source);

        // Closed before the save, like adding and deleting: a double click
        // finds nothing left to save.
        _finished();
        await _store.UpdateAsync(_entry);
    }

    public override void Cancel() => _finished();

    public override bool CancelLosesWords =>
        Title != _entry.Title || Body != _entry.Body || Tags != TagText.Write(_entry.Tags)
        || Source.Read() != _entry.Source;
}
