// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// How large each kind of text was left, by its key. Kept with the computer's
/// settings: a screen is large or small, and a diary is not (DESIGN §7).
/// </summary>
public interface IZoomKeeper
{
    /// <summary>In percent, or null for never changed.</summary>
    int? PercentOf(string text);

    /// <summary>Not worth a word when it fails: the text is then as large as before.</summary>
    Task RememberAsync(string text, int percent);
}
