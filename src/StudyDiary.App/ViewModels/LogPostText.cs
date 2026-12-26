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
/// One post of the daily log as it is read, the same on the log's page and in
/// review: when it was written, and the words.
/// </summary>
public class LogPostText
{
    internal LogPostText(DayLog post)
        : this(post, post.Body)
    {
    }

    /// <param name="body">What to show of its words, where a part stands elsewhere.</param>
    internal LogPostText(DayLog post, string body)
    {
        Time = TimeText.TimeOfDay(post.CreatedAt);
        Body = body;
    }

    public string Time { get; }

    public string Body { get; }
}
