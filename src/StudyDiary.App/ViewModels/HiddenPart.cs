// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A part of a figure that review covers until it is recalled (DESIGN §9), in
/// percent of the figure's width and height, so it holds at any size.
/// </summary>
public readonly record struct HiddenPart(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;

    public double Bottom => Top + Height;

    /// <summary>
    /// The part between two corners, whichever they are, cut off at the
    /// figure's edges.
    /// </summary>
    public static HiddenPart Between(double x1, double y1, double x2, double y2)
    {
        var (left, right) = InOrder(x1, x2);
        var (top, bottom) = InOrder(y1, y2);
        return new(left, top, Rounded(right - left), Rounded(bottom - top));
    }

    /// <summary>The same size, moved as far as the figure allows.</summary>
    public HiddenPart MovedTo(double left, double top) => this with
    {
        Left = Rounded(Math.Clamp(left, 0, 100 - Width)),
        Top = Rounded(Math.Clamp(top, 0, 100 - Height)),
    };

    public bool Contains(double x, double y) => x >= Left && x <= Right && y >= Top && y <= Bottom;

    private static (double Low, double High) InOrder(double a, double b)
    {
        var (first, second) = (Rounded(Math.Clamp(a, 0, 100)), Rounded(Math.Clamp(b, 0, 100)));
        return (Math.Min(first, second), Math.Max(first, second));
    }

    // One decimal is a pixel in a figure a thousand wide, and keeps the text
    // it is written in short.
    private static double Rounded(double percent) => Math.Round(percent, 1);
}

/// <summary>
/// Hidden parts as they are written after an image's name, in the place
/// markdown has for a title: <c>hidden: 12.5 30 20 8, 40 50 10 5</c>. Each is
/// left, top, width and height.
/// </summary>
internal static class HiddenPartsText
{
    private const string Mark = "hidden:";

    /// <summary>
    /// None for any other title. One that cannot be read is left out, and the
    /// rest still hide what they should.
    /// </summary>
    public static ImmutableArray<HiddenPart> Read(string? title) =>
        title is null || !title.StartsWith(Mark, StringComparison.Ordinal)
            ? []
            : [.. title[Mark.Length..].Split(',').Select(ReadOne).OfType<HiddenPart>()];

    public static string Write(IEnumerable<HiddenPart> parts) =>
        $"{Mark} " + string.Join(", ", parts.Select(part => string.Create(
            CultureInfo.InvariantCulture, $"{part.Left} {part.Top} {part.Width} {part.Height}")));

    private static HiddenPart? ReadOne(string text)
    {
        var numbers = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(word => double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                && double.IsFinite(number) ? number : (double?)null)
            .ToArray();
        if (numbers is not [{ } left, { } top, { } width, { } height])
            return null;

        var part = HiddenPart.Between(left, top, left + width, top + height);
        return width > 0 && height > 0 && part is { Width: > 0, Height: > 0 } ? part : null;
    }
}
