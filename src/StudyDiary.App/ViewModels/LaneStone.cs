// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>A day written on, as a stone on memory lane.</summary>
/// <param name="Place">Which one it is, counted from the first day.</param>
/// <param name="Label">Its date, with the year only when that is another than the shown day's.</param>
/// <param name="Way">
/// How far it is from the shown day, and the first line written on it.
/// </param>
/// <param name="StepsAway">0 for the day shown, -1 for the one before it, and so on.</param>
public sealed record LaneStone(DateOnly Day, int Place, string Label, string Way, int StepsAway)
{
    public bool IsHere => StepsAway == 0;
}
