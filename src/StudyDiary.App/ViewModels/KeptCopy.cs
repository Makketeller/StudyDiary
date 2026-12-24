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
/// A copy of the diary with what kind it is, in words for the user.
/// </summary>
/// <param name="IsOfThisDiary">
/// False for a backup of another diary in the same folder. Everything in it
/// would look like a deleted entry here.
/// </param>
public sealed record KeptCopy(DiaryCopy Copy, string Kind, bool IsOfThisDiary = true);
