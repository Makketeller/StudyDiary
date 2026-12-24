// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>A graph as it was asked for: its formulas and what stands around them, all as typed.</summary>
/// <param name="From">Where x begins, a number that may be written as "-2π".</param>
/// <param name="Across">The name of the axis across, or nothing.</param>
/// <param name="Up">The name of the axis going up, or nothing.</param>
public sealed record Graph(ImmutableArray<string> Formulas, string From, string To, string Across = "", string Up = "")
{
    /// <summary>More curves than this in one graph are hard to tell apart.</summary>
    public const int MostCurves = 3;
}
