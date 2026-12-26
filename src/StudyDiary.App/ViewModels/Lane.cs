// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The shape of memory lane (DESIGN §5), in a measure of its own that the page
/// makes larger or smaller. It has a stone for every day written on, one as far
/// from the next as any other: how long nothing was written is never seen.
/// </summary>
public static class Lane
{
    /// <summary>From one stone to the next.</summary>
    public const double BetweenStones = 236;

    /// <summary>How far down the lane is on average, from the top of its picture.</summary>
    public const double Middle = 118;

    /// <summary>How far down the lane's middle is at this place along it.</summary>
    public static double DepthAt(double place) => Middle + 26 * Math.Sin(place / 170 + 0.6);
}
