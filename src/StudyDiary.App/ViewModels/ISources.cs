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

/// <summary>
/// What a session may know of the papers: where an entry came from, and how to
/// look there. It has no way to change one (ARCHITECTURE).
/// </summary>
public interface ISources
{
    /// <summary>Where the entry came from, or null.</summary>
    SourceNote? NoteOf(Entry entry);

    /// <summary>
    /// Opens a paper's PDF to read, at a page or with null where it was left.
    /// Returns why that did not work, or null.
    /// </summary>
    Task<string?> OpenPdfAsync(Paper paper, int? page);
}
