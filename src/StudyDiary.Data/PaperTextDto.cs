// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.Json.Serialization;

namespace StudyDiary.Data;

/// <summary>The text of one PDF as it sits on disk.</summary>
internal sealed class PaperTextDto
{
    /// <summary>Which way of reading a page made it.</summary>
    [JsonRequired]
    public int Version { get; set; }

    /// <summary>The size of the PDF it was taken from, which tells when that changed.</summary>
    [JsonRequired]
    public long PdfBytes { get; set; }

    [JsonRequired]
    public List<string> Pages { get; set; } = [];
}
