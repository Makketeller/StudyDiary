// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// Whether a copy of a diary can be restored: exactly one of the cases
/// below, shaped like <see cref="OpenOutcome"/> (ARCHITECTURE).
/// </summary>
public abstract record CopyCheck
{
    private CopyCheck() { }

    public sealed record Passed : CopyCheck;

    /// <summary>Saved by a newer version of the app, so not damaged.</summary>
    public sealed record Newer(int FileSchemaVersion, int SupportedSchemaVersion) : CopyCheck;

    /// <summary>Damaged, or not a backup of a diary at all.</summary>
    public sealed record Refused(DamageDetail Detail) : CopyCheck;
}
