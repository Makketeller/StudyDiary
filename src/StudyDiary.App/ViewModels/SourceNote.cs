// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Papers;

namespace StudyDiary.App.ViewModels;

/// <summary>An entry's source as it is shown.</summary>
/// <param name="Text">Such as "Author 2024, p. 3".</param>
/// <param name="Paper">Null once the paper is deleted.</param>
/// <param name="HasPdf">True when there is a PDF to open.</param>
public sealed record SourceNote(string Text, Paper? Paper, bool HasPdf);
