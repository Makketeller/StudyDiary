// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Domain.Scheduling;

/// <summary>
/// The one thing the app says about what someone remembers (DESIGN §5): the
/// latest answer was a pass, after a wait of a month or longer.
/// </summary>
public static class StillKnown
{
    private const int DaysInAMonth = 30;

    /// <summary>
    /// Read from the box alone. A pass is the only way up and a fail goes back
    /// to box 1, so whatever is in a box above the first was passed after the
    /// wait of the box below it, or of its own at the cap, which is longer.
    /// </summary>
    public static bool IsTrueOf(ReviewState state, LeitnerLadder ladder)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(ladder);

        // A box above the cap is possible after a ladder has shrunk.
        return state.Box > 1
            && IsAMonthOrLonger(ladder.IntervalForBox(Math.Min(state.Box - 1, ladder.MaxBox)));
    }

    private static bool IsAMonthOrLonger(ReviewInterval wait) =>
        wait.Unit is IntervalUnit.Month or IntervalUnit.Year || wait.Count >= DaysInAMonth;
}
