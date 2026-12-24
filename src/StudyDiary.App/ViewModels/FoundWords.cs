// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>One place in a paper with the words looked for.</summary>
/// <param name="Places">Several where they go on to the next line.</param>
public sealed record FoundWords(int Page, TextRange Range, ImmutableArray<PageRect> Places);
