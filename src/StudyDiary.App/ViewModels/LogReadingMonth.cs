// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>The written days of one month in the book, which begins on a new page.</summary>
/// <param name="Name">Such as "December 2026".</param>
public sealed record LogReadingMonth(string Name, ImmutableArray<LogReadingDay> Days);
