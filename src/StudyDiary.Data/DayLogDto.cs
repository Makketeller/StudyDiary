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
/// One log post as it sits on disk. Every key is required, also the one that
/// may be null: no release wrote a post without them (DESIGN §7).
/// </summary>
internal sealed class DayLogDto
{
    [JsonRequired]
    public Guid Id { get; set; }

    [JsonRequired]
    public string Body { get; set; } = "";

    [JsonRequired]
    public DateOnly CreatedOn { get; set; }

    [JsonRequired]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonRequired]
    public DateTimeOffset? ModifiedAt { get; set; }
}
