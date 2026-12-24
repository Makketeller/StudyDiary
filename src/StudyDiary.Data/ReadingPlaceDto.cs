// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.Json.Serialization;

namespace StudyDiary.Data;

/// <summary><see cref="ReadingPlace"/> as <c>settings.json</c> holds it.</summary>
internal sealed class ReadingPlaceDto
{
    [JsonRequired]
    public int Page { get; set; }

    [JsonRequired]
    public double Down { get; set; }

    [JsonRequired]
    public double? Zoom { get; set; }
}
