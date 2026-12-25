// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Tells a failure outside the app, such as a stick that is not plugged in
/// or a full disk, from a bug. Asked only where the diary itself is not being
/// saved, so the app can say what went wrong and carry on (ARCHITECTURE).
/// </summary>
internal static class OutsideFailure
{
    public static bool Is(Exception e) => e is IOException or UnauthorizedAccessException;

    /// <summary>What a sheet says that keeps its words, since they could not be saved.</summary>
    public static string NotSaved(Exception e) =>
        $"This couldn't be saved, so your words are still here. The computer says: {e.Message}";
}
