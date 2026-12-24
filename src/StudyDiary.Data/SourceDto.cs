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
/// An entry's source as it sits on disk, with every key required: either the
/// paper's id or, once the paper is deleted, its name.
/// </summary>
internal sealed class SourceDto
{
    [JsonRequired]
    public Guid? PaperId { get; set; }

    [JsonRequired]
    public string? PaperName { get; set; }

    [JsonRequired]
    public int? Page { get; set; }

    [JsonRequired]
    public bool IsAnswer { get; set; }
}
