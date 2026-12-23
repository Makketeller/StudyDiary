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
/// Writing a new entry. Made by the diary, which learns through <c>added</c>
/// of the entry once it is saved, and through <c>closed</c> that the sheet is
/// done with, saved or not.
/// </summary>
public sealed class NewEntryViewModel : WritingViewModel
{
    private readonly IEntryStore _store;
    private readonly TimeProvider _clock;
    private readonly Action<Entry> _added;
    private readonly Action _closed;

    internal NewEntryViewModel(
        IEntryStore store, IFilePicker files, TimeProvider clock, SymbolsViewModel symbols,
        Action<Entry> added, Action closed)
        : base(store.Attachments, files, title: "", body: "", tags: "", symbols)
    {
        _store = store;
        _clock = clock;
        _added = added;
        _closed = closed;
    }

    public override async Task SaveAsync()
    {
        var now = _clock.GetLocalNow();
        var entry = Entry.Create(Title, Body, DateOnly.FromDateTime(now.DateTime), now);
        entry.SetTags(TagText.Read(Tags));

        // Emptied and closed before the save, so the button disables at once
        // and a double click cannot add the same entry twice.
        Title = "";
        Body = "";
        Tags = "";
        Close();

        await _store.AddAsync(entry);
        _added(entry);
    }

    // The words stay, and are there when the sheet is opened again: a slip
    // of the mouse must not cost a page of writing.
    public override void Cancel() => Close();

    private void Close()
    {
        ImageProblem = null;
        _closed();
    }
}
