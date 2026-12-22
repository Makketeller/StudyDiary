// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.Json.Serialization;

namespace StudyDiary.Data;

/// <summary><see cref="WindowPlacement"/> as <c>settings.json</c> holds it.</summary>
internal sealed class WindowPlacementDto
{
    [JsonRequired]
    public int X { get; set; }

    [JsonRequired]
    public int Y { get; set; }

    [JsonRequired]
    public double Width { get; set; }

    [JsonRequired]
    public double Height { get; set; }

    [JsonRequired]
    public bool IsMaximized { get; set; }
}
