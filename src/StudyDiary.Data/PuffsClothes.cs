// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// What Puff, the bird, wears. The words as they were written: which outfits
/// and days there are is the screens' business (DESIGN §10).
/// </summary>
/// <param name="Birthday">Month and day, such as "03-14".</param>
/// <param name="DressesForTheDay">Whether it dresses for holidays and its birthday by itself.</param>
public sealed record PuffsClothes(string? Outfit, DateOnly? PickedOn, string? Birthday, bool DressesForTheDay);
