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
/// One entry as it sits on disk: settable properties, built empty and
/// filled in. Nests its <see cref="ReviewStateDto"/> and carries its own
/// review history, which has no counterpart on <c>Entry</c> (ARCHITECTURE).
/// </summary>
internal sealed class EntryDto
{
    [JsonRequired]
    public Guid Id { get; set; }
    
    [JsonRequired]
    public string Title { get; set; } = "";
    
    [JsonRequired]
    public string Body { get; set; } = "";
    
    [JsonRequired]
    public DateOnly CreatedOn { get; set; }
    
    [JsonRequired]
    public DateTimeOffset CreatedAt { get; set; }

    // Not required: files written before schemaVersion 2 lack the key, and
    // absent reads as null, never edited (DESIGN §7).
    public DateTimeOffset? ModifiedAt { get; set; }

    // Not required: files written before schemaVersion 3 lack the key, and
    // absent reads as no tags (DESIGN §7).
    public List<string> Tags { get; set; } = [];

    // Not required: files written before schemaVersion 13 lack the key, and
    // absent reads as null, no source (DESIGN §7).
    public SourceDto? Source { get; set; }

    [JsonRequired]
    public ReviewStateDto ReviewState { get; set; } = new();
    
    [JsonRequired]
    public List<ReviewRecordDto> ReviewHistory { get; set; } = [];
}
