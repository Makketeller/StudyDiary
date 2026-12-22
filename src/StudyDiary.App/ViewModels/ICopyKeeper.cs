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
/// The copies a diary can be restored from, and the restoring, as the
/// screens see them. Written by App beside the JSON store, so no screen names
/// it (ARCHITECTURE).
/// </summary>
/// <remarks>
/// Here and on <see cref="IDiaryKeeper"/>, a failure outside the app, such as
/// a missing folder, is an exception that <see cref="OutsideFailure"/>
/// recognises. The diary is unchanged, so a screen says so and carries on.
/// </remarks>
public interface ICopyKeeper
{
    /// <summary>Every copy the app knows where to find, newest first.</summary>
    Task<IReadOnlyList<KeptCopy>> FindCopiesAsync();

    /// <summary>Whether a copy can be restored. Changes nothing.</summary>
    Task<CopyCheck> CheckAsync(DiaryCopy copy);

    /// <summary>
    /// Replaces the diary with a copy that passed the check, keeping what it
    /// replaces, and shows the restored diary.
    /// </summary>
    Task RestoreAsync(DiaryCopy copy);
}
