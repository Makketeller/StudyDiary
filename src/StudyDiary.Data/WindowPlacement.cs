// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// Where the window was when the app closed. The position is in the
/// screen's own pixels and the size in Avalonia's units, as the window
/// gives them. When maximized, both say where it goes back to.
/// </summary>
public sealed record WindowPlacement(int X, int Y, double Width, double Height, bool IsMaximized);
