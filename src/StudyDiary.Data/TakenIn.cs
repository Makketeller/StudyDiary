// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.Data;

/// <summary>What the diary found waiting from quick capture, oldest first.</summary>
/// <param name="Entries">The new entries.</param>
/// <param name="Posts">The new posts in the daily log.</param>
/// <param name="Unreadable">Files that hold no thought. They are left where they are.</param>
public sealed record TakenIn(
    IReadOnlyList<Entry> Entries, IReadOnlyList<DayLog> Posts, IReadOnlyList<string> Unreadable);
