// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>Something picked from a page, to write an entry about.</summary>
/// <param name="Page">Counted from 1.</param>
/// <param name="Marks">The parts of the page that are lit up.</param>
/// <param name="Area">What a picture of it shows.</param>
/// <param name="Text">What it says, or null for a figure.</param>
public sealed record Passage(int Page, ImmutableArray<PageRect> Marks, PageRect Area, string? Text);

/// <summary>What an entry keeps of a passage (DESIGN §9).</summary>
public enum PassageUse
{
    Text,
    Picture,
    LeftOut,
}
