// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>How Puff dances at the end of a review (DESIGN §10).</summary>
public enum DanceKind
{
    None,

    /// <summary>For ten entries.</summary>
    Small,

    /// <summary>For twenty.</summary>
    Big,

    /// <summary>When nothing is ready any more: the big one, a somersault and confetti.</summary>
    Finale,
}
