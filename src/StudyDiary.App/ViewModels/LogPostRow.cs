// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// One post on the daily log's page, with what can be done to it: each post
/// has its own buttons, so each carries its own functions.
/// </summary>
public sealed class LogPostRow
{
    private readonly Action _edit;
    private readonly Action _askToDelete;

    internal LogPostRow(DayLog post, Action edit, Action askToDelete)
    {
        Time = TimeText.TimeOfDay(post.CreatedAt);
        Body = post.Body;
        _edit = edit;
        _askToDelete = askToDelete;
    }

    public string Time { get; }

    public string Body { get; }

    public void Edit() => _edit();

    public void AskToDelete() => _askToDelete();
}
