// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>What a click on something found asks of the diary around the search.</summary>
/// <param name="OpenEntry">Shows an entry in the diary.</param>
/// <param name="OpenDay">Shows a day of the daily log.</param>
/// <param name="OpenPaper">Shows a paper's own page.</param>
/// <param name="ReadAsync">Opens a paper's PDF at a page, with some words on it lit up.</param>
internal sealed record SearchActions(
    Action<Entry> OpenEntry,
    Action<DateOnly> OpenDay,
    Action<Paper> OpenPaper,
    Func<Paper, int, string, Task> ReadAsync);
