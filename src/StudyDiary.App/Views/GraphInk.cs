// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;
using Avalonia.Media;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Views;

/// <summary>What a graph is drawn with: the colours of the theme, and its letters.</summary>
/// <param name="Curves">One for each curve.</param>
/// <param name="Text">Names and formulas.</param>
/// <param name="Grid">The lines behind the curves.</param>
/// <param name="Axis">The lines through 0 and the numbers.</param>
/// <param name="Fields">The colours of heights and strengths.</param>
internal sealed record GraphInk(
    IReadOnlyList<IBrush?> Curves, IBrush? Text, IBrush? Grid, IBrush? Axis, GraphColours Fields, FontFamily Font)
{
    private const double LetterSize = 13;

    public const double Thickness = 2.2;

    /// <summary>
    /// How the line of a curve is broken, so that nobody has to tell curves
    /// apart by their colour.
    /// </summary>
    public static IDashStyle? DashOf(int curve) => curve switch
    {
        0 => null,
        1 => new DashStyle([4, 3], 0),
        _ => new DashStyle([0.5, 2.5], 0),
    };

    public Pen PenOf(int curve) => new(Curves[curve], Thickness, DashOf(curve), PenLineCap.Round, PenLineJoin.Round);

    /// <param name="room">Where it ends with "…" if it is longer.</param>
    public FormattedText Words(string text, IBrush? brush, double? room = null)
    {
        var words = new FormattedText(
            text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Font), LetterSize, brush);
        if (room is { } most)
        {
            words.MaxLineCount = 1;
            words.Trimming = TextTrimming.CharacterEllipsis;
            words.MaxTextWidth = Math.Max(most, 1);
        }

        return words;
    }

    public FormattedText Number(string text) => Words(text, Axis);
}

/// <summary>The names on the axes, or nothing for one that has none.</summary>
/// <param name="Third">Of the height or of the colours.</param>
internal readonly record struct GraphNames(string Across, string Up, string Third);
