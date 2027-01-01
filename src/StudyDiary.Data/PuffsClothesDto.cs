// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

internal sealed class PuffsClothesDto
{
    public string? Outfit { get; set; }

    /// <summary>When that was picked: one picked on a holiday is worn through it.</summary>
    public DateOnly? PickedOn { get; set; }

    public string? Birthday { get; set; }

    /// <summary>Whether the bird dresses for the day by itself. It does until that is turned off.</summary>
    public bool? DressesForTheDay { get; set; }
}
