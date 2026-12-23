// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.Data;

/// <summary>
/// Where the daily log is kept (DESIGN §8). Apart from
/// <see cref="IEntryStore"/>, so a review, which is handed only that, has no
/// way to change the log. Await every call, as there.
/// </summary>
public interface IDayLogStore
{
    /// <summary>
    /// Every post, in no promised order. The posts are the caller's own, as
    /// entries are.
    /// </summary>
    Task<IReadOnlyList<DayLog>> GetDayLogsAsync();

    /// <summary>Keeps a new post.</summary>
    /// <exception cref="InvalidOperationException">
    /// A post with this id is already held. Nothing is changed.
    /// </exception>
    Task AddDayLogAsync(DayLog post);

    /// <summary>Replaces the held post that has this id.</summary>
    /// <exception cref="KeyNotFoundException">
    /// No post with this id is held. Nothing is changed.
    /// </exception>
    Task UpdateDayLogAsync(DayLog post);

    /// <summary>Removes a post.</summary>
    /// <exception cref="KeyNotFoundException">
    /// No post with this id is held. Nothing is changed.
    /// </exception>
    Task DeleteDayLogAsync(Guid id);
}
