// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>What Puff, the bird, is doing: one thing for each kind of page (DESIGN §10).</summary>
public enum PuffPose
{
    Perched,
    Writing,
    Reading,
    Searching,
    LookingBack,
    Practising,

    /// <summary>At the end of a session, however it went.</summary>
    TakingOff,

    /// <summary>Where there is nothing to do.</summary>
    Asleep,
}
