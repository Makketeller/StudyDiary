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
/// One thought from quick capture as it sits on disk, until the diary takes it
/// in: only what an entry needs that the diary cannot make up.
/// </summary>
internal sealed class CapturedDto
{
    /// <summary>The id its entry or its log post gets, so it can never be taken in twice.</summary>
    [JsonRequired]
    public Guid Id { get; set; }

    /// <summary>True for a post in the daily log, which has no title and no tags.</summary>
    [JsonRequired]
    public bool IsLogPost { get; set; }

    [JsonRequired]
    public string Title { get; set; } = "";

    [JsonRequired]
    public List<string> Tags { get; set; } = [];

    [JsonRequired]
    public string Body { get; set; } = "";

    [JsonRequired]
    public DateOnly CreatedOn { get; set; }

    [JsonRequired]
    public DateTimeOffset CreatedAt { get; set; }
}
