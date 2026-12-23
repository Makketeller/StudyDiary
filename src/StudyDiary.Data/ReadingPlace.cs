// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>Where someone is in a paper.</summary>
/// <param name="Page">The page being read, counted from 1.</param>
/// <param name="Down">
/// How far down that page the window begins: 0 at its top, 1 at its end, and
/// less than 0 when some of the page before is still in view.
/// </param>
/// <param name="Zoom">1 for the size on paper, or null for as wide as fits.</param>
public sealed record ReadingPlace(int Page, double Down = 0, double? Zoom = null);
