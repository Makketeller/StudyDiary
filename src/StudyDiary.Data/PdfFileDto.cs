// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.Json.Serialization;

namespace StudyDiary.Data;

/// <summary>A paper's PDF as its file and what the user called it.</summary>
internal sealed class PdfFileDto
{
    [JsonRequired]
    public string File { get; set; } = "";

    [JsonRequired]
    public string Label { get; set; } = "";
}
