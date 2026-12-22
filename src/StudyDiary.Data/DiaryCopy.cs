// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// A whole diary kept somewhere other than its own two files: one of the
/// app's recovery copies or a backup (DESIGN §7). Either can be restored, or
/// give back a single entry. Only Data can make one (ARCHITECTURE).
/// </summary>
public abstract record DiaryCopy
{
    private protected DiaryCopy(DateTime takenAt)
    {
        TakenAt = takenAt;
    }

    /// <summary>
    /// When it was taken, as the clock on the wall read then.
    /// </summary>
    public DateTime TakenAt { get; }

    /// <summary>Its two files as they are now, not yet checked.</summary>
    /// <exception cref="RefusedFileException">
    /// A file is missing, or a backup is not one.
    /// </exception>
    internal abstract Task<ProfileFiles> ReadFilesAsync();
}
