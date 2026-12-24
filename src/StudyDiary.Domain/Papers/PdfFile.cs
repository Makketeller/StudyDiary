// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Domain.Papers;

/// <summary>A paper's PDF, which is a file beside the diary (DESIGN §7).</summary>
/// <param name="Name">The name the app gave the file.</param>
/// <param name="Label">What the user's file was called. Only ever shown.</param>
public sealed record PdfFile(string Name, string Label);
