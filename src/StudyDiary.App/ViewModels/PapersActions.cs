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

/// <summary>What the papers ask of the diary around them.</summary>
/// <param name="ShowSheet">Shows a sheet over the diary, or with null closes it.</param>
/// <param name="OpenEntry">Shows an entry in the diary.</param>
/// <param name="Write">
/// Opens a new entry from a paper. True for one that answers its question.
/// </param>
/// <param name="ShowEntriesFrom">Shows the diary filtered to one paper.</param>
/// <param name="ReadAsync">Opens a paper's PDF, a file, at a page or where it was left.</param>
/// <param name="PapersChanged">Told after a paper came, changed or went.</param>
internal sealed record PapersActions(
    Action<PaperSheetViewModel?> ShowSheet,
    Action<Entry> OpenEntry,
    Action<Paper, bool> Write,
    Action<Paper> ShowEntriesFrom,
    Func<Paper, string, int?, Task> ReadAsync,
    Action PapersChanged);
