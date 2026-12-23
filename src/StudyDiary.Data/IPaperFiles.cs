// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// The PDFs of papers, each a file of its own beside the diary (DESIGN §7).
/// Nothing here deletes or changes one. What can go wrong is as for
/// <see cref="IAttachments"/>.
/// </summary>
public interface IPaperFiles
{
    /// <summary>Keeps a copy of a PDF under a new name.</summary>
    /// <returns>The name, or null when it is not a PDF.</returns>
    Task<string?> AddAsync(Stream pdf);

    /// <summary>The full path of a PDF, or null when its file is missing.</summary>
    string? Find(string name);
}
