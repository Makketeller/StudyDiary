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

/// <summary>What the reader asks of the diary around it.</summary>
/// <param name="BackText">Where closing it leads, such as "Papers".</param>
/// <param name="Closed">Told when the reader is done with.</param>
/// <param name="OpenElsewhereAsync">
/// Opens the PDF in the system's own program. Returns why not, or null.
/// </param>
/// <param name="OpenEntry">Leaves the reader for an entry in the diary.</param>
/// <param name="CanOpenEntries">False where that would end a session.</param>
internal sealed record ReaderActions(
    string BackText,
    Action Closed,
    Func<Paper, Task<string?>> OpenElsewhereAsync,
    Action<Entry> OpenEntry,
    bool CanOpenEntries);
