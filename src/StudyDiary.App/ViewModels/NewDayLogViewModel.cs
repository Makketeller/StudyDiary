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
/// Writing a new post in the daily log. Like <see cref="NewEntryViewModel"/>,
/// one is kept for as long as the diary is open, so cancelled words are there
/// the next time.
/// </summary>
public sealed class NewDayLogViewModel : WritingViewModel
{
    private readonly IDayLogStore _store;
    private readonly TimeProvider _clock;
    private readonly Action<DayLog> _added;
    private readonly Action _closed;

    private DateOnly _day;

    internal NewDayLogViewModel(
        IDayLogStore store, IAttachments attachments, IFilePicker files, TimeProvider clock, WritingPanels panels,
        Action<DayLog> added, Action closed)
        : base(attachments, files, title: "", body: "", tags: "", SourcePickerViewModel.Empty(), panels)
    {
        _store = store;
        _clock = clock;
        _added = added;
        _closed = closed;
    }

    public override string LogDay => TimeText.Day(_day);

    /// <summary>
    /// The day is settled when the sheet opens and not when it is saved, so
    /// what is begun before midnight stays on the day it is about.
    /// </summary>
    internal void StartOn(DateOnly day)
    {
        _day = day;
        OnPropertyChanged(nameof(LogDay));
    }

    /// <summary>True when something was typed that is not saved.</summary>
    internal bool HasWords => !string.IsNullOrWhiteSpace(Body);

    public override async Task SaveAsync()
    {
        var post = DayLog.Create(Body, _day, _clock.GetLocalNow());

        if (!await TrySaveAsync(() => _store.AddDayLogAsync(post)))
            return;

        Body = "";
        Close();
        _added(post);
    }

    public override void Cancel()
    {
        if (!IsSaving)
            Close();
    }

    private void Close()
    {
        Problem = null;
        _closed();
    }
}
