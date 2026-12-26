// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>What the card on memory lane shows: one thing at a time (DESIGN §5).</summary>
public enum LookBackCard
{
    /// <summary>What was written in the log that day, or the entries when that is all there is.</summary>
    Day,

    /// <summary>The entries of a day that has something in the log too.</summary>
    LearnedThatDay,

    /// <summary>An entry from any day that is still known.</summary>
    StillWithYou,
}
