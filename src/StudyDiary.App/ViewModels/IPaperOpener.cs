// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Opens PDFs to read in the app, and knows where each paper was left. An
/// interface, so view models stay free of the PDF engine and the settings file
/// (ARCHITECTURE).
/// </summary>
public interface IPaperOpener
{
    /// <summary>Opens a PDF by its full path. Never throws for what is wrong with the file.</summary>
    /// <param name="password">For a locked one. It is used once and kept nowhere.</param>
    Task<PdfOpening> OpenAsync(string file, string? password = null);

    /// <summary>Where the paper was left, or null when it was never read here.</summary>
    ReadingPlace? PlaceIn(Guid paperId);

    /// <summary>
    /// Remembers where the paper was left. Not worth a word when it fails: the
    /// next time it opens a little earlier.
    /// </summary>
    Task RememberAsync(Guid paperId, ReadingPlace place);
}
