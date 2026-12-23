// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// The words inside the PDFs, taken out once so that they can be searched
/// (DESIGN §9). Not part of the diary: all of it can be made again.
/// </summary>
public interface IPaperTexts
{
    /// <summary>
    /// The text of each page of a PDF, or null when it has to be taken out:
    /// it never was, the PDF changed since, or it cannot be read.
    /// </summary>
    Task<IReadOnlyList<string>?> ReadAsync(string pdfName);

    /// <summary>Keeps the text of a PDF, in place of what was kept of it.</summary>
    Task KeepAsync(string pdfName, IReadOnlyList<string> pages);

    /// <summary>
    /// Deletes the text of every other PDF, so that nothing stays behind of a
    /// paper that was deleted.
    /// </summary>
    void KeepOnly(IReadOnlySet<string> pdfNames);
}
