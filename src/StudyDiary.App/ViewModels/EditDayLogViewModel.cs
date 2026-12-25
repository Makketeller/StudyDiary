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

/// <summary>Editing the words of one post in the daily log.</summary>
public sealed class EditDayLogViewModel : WritingViewModel
{
    private readonly DayLog _post;
    private readonly IDayLogStore _store;
    private readonly TimeProvider _clock;
    private readonly Action _finished;

    internal EditDayLogViewModel(
        DayLog post, IDayLogStore store, IAttachments attachments, IFilePicker files,
        TimeProvider clock, WritingPanels panels, Action finished)
        : base(attachments, files, title: "", post.Body, tags: "", SourcePickerViewModel.Empty(), panels)
    {
        _post = post;
        _store = store;
        _clock = clock;
        _finished = finished;
    }

    public override string LogDay => TimeText.Day(_post.CreatedOn);

    public override async Task SaveAsync()
    {
        // Nothing changed, so nothing is written.
        if (Body == _post.Body)
        {
            _finished();
            return;
        }

        // In a copy first, as for an entry.
        var (body, now) = (Body, _clock.GetLocalNow());
        var changed = new DayLog(_post.Id, _post.Body, _post.CreatedOn, _post.CreatedAt, _post.ModifiedAt);
        changed.Edit(body, now);
        if (!await TrySaveAsync(() => _store.UpdateDayLogAsync(changed)))
            return;

        _post.Edit(body, now);
        _finished();
    }

    public override void Cancel()
    {
        if (!IsSaving)
            _finished();
    }

    public override bool CancelLosesWords => Body != _post.Body;
}
