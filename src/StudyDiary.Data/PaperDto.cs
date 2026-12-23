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
/// One paper as it sits on disk. Every key is required, also those that may be
/// null: no release wrote a paper without them (DESIGN §7).
/// </summary>
internal sealed class PaperDto
{
    [JsonRequired]
    public Guid Id { get; set; }

    [JsonRequired]
    public string Title { get; set; } = "";

    // Said outright: the naming policy would make it bibTeX.
    [JsonRequired]
    [JsonPropertyName("bibtex")]
    public string? BibTeX { get; set; }

    [JsonRequired]
    public PdfFileDto? Pdf { get; set; }

    [JsonRequired]
    public DateTimeOffset AddedAt { get; set; }
}
