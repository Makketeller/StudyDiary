// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>One day in the daily log's list.</summary>
/// <param name="MonthHeading">
/// The month, on the first row of each, or null (as <see cref="EntryRow"/>
/// has its day).
/// </param>
/// <param name="Preview">The first line written that day.</param>
public sealed record LogDayRow(DateOnly Day, string? MonthHeading, ImmutableArray<TextPiece> Preview)
{
    /// <summary>Such as "Tuesday 22". The month is over it.</summary>
    public string Name => TimeText.DayOfMonth(Day);
}
