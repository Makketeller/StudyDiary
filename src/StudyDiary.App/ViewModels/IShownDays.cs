// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Which old days "Look back" has shown, so that it can show others. Kept with
/// the computer's settings: reading an old day changes nothing in the diary
/// (DESIGN §7).
/// </summary>
public interface IShownDays
{
    /// <summary>The days shown, each with the day it was last shown on.</summary>
    IReadOnlyDictionary<DateOnly, DateOnly> All { get; }

    /// <summary>
    /// Replaces what is remembered. Not worth a word when it fails: a day may
    /// then be shown twice.
    /// </summary>
    Task RememberAsync(IReadOnlyDictionary<DateOnly, DateOnly> shown);
}
