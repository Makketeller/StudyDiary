// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.Json.Serialization;

namespace StudyDiary.Data;

/// <summary>
/// <c>payload.json</c> as it sits on disk: everything except the header
/// (DESIGN §7), in exactly two top-level keys (ARCHITECTURE).
/// </summary>
internal sealed class PayloadDto
{
    [JsonRequired]
    public List<EntryDto> Entries { get; set; } = [];

    [JsonRequired]
    public List<DayLogDto> DayLogs { get; set; } = [];
}
