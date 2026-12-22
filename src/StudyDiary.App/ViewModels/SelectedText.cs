// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


namespace StudyDiary.App.ViewModels;

/// <summary>
/// A text and what is selected in it, from <paramref name="Start"/> up to
/// <paramref name="End"/>. With the two equal it is a cursor.
/// </summary>
public readonly record struct SelectedText(string Text, int Start, int End);
