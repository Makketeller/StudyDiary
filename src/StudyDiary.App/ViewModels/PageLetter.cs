// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>One character of a page, where it was placed.</summary>
/// <param name="Box">
/// As high as its font, not as the letter. Empty for a space or a line break
/// that the page does not hold and the engine worked out.
/// </param>
/// <param name="Baseline">The height of the line it stands on.</param>
/// <param name="BreaksWord">
/// True for a hyphen at the end of a line with the rest of its word on the next.
/// </param>
/// <param name="IsMath">True for one from a font that only formulas use.</param>
/// <param name="Ink">
/// What is drawn, for a sign of a formula: its font can be many times as high.
/// </param>
/// <param name="Font">
/// A number for its font, for a sign that means nothing without it (see
/// <see cref="JoinedLetters"/>). 0 for all others.
/// </param>
public readonly record struct PageLetter(
    char Character, PageRect Box, double Baseline, bool BreaksWord = false, bool IsMath = false, PageRect? Ink = null,
    int Font = 0)
{
    /// <summary>The part of the page it takes up.</summary>
    public PageRect Reach => Ink ?? Box;

    public bool HasPlace => Box.Width > 0 && Box.Height > 0;
}
