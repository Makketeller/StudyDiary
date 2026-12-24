// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A place on a page, in points (72 to an inch) from its top left corner. A
/// PDF itself counts from the bottom; only the engine knows.
/// </summary>
public readonly record struct PagePoint(double X, double Y);

/// <summary>A part of a page, in points from its top left corner.</summary>
public readonly record struct PageRect(double Left, double Top, double Right, double Bottom)
{
    public double Width => Right - Left;

    public double Height => Bottom - Top;

    public double CentreX => (Left + Right) / 2;

    public double CentreY => (Top + Bottom) / 2;

    /// <summary>The part between two corners, whichever they are.</summary>
    public static PageRect Between(PagePoint a, PagePoint b) => new(
        Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));

    public bool Contains(PagePoint point) =>
        point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;

    public bool Overlaps(PageRect other) =>
        Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;

    public PageRect Union(PageRect other) => new(
        Math.Min(Left, other.Left), Math.Min(Top, other.Top),
        Math.Max(Right, other.Right), Math.Max(Bottom, other.Bottom));

    public PageRect Grow(double by) => new(Left - by, Top - by, Right + by, Bottom + by);

    /// <summary>What of it is on a page of this size.</summary>
    public PageRect Within(PageSize page) => new(
        Math.Clamp(Left, 0, page.Width), Math.Clamp(Top, 0, page.Height),
        Math.Clamp(Right, 0, page.Width), Math.Clamp(Bottom, 0, page.Height));
}

/// <summary>A part of one of the pages.</summary>
/// <param name="Page">Counted from 1.</param>
public readonly record struct PagePart(int Page, PageRect Area);

/// <summary>How large a page is, in points, the way it is shown.</summary>
public readonly record struct PageSize(double Width, double Height);
