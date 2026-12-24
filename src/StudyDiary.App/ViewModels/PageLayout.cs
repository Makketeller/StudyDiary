// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
using StudyDiary.Data;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Where the pages of a PDF lie on screen: under each other, in the middle, at
/// one size. Lengths are in the screen's units.
/// </summary>
public sealed class PageLayout
{
    /// <summary>The space around each page.</summary>
    public const double Gap = 16;

    /// <summary>A screen has 96 units to an inch, and a page 72 points.</summary>
    public const double UnitsAPoint = 96.0 / 72;

    private readonly ImmutableArray<PageSize> _pages;
    private readonly ImmutableArray<double> _tops;
    private readonly double _scale;

    /// <param name="zoom">1 for the size on paper.</param>
    /// <param name="width">How much room there is. Wider pages make it wider.</param>
    public PageLayout(ImmutableArray<PageSize> pages, double zoom, double width)
    {
        _pages = pages;
        _scale = zoom * UnitsAPoint;
        Width = Math.Max(width, pages.Max(page => page.Width) * _scale + 2 * Gap);

        var tops = ImmutableArray.CreateBuilder<double>(pages.Length);
        var top = Gap;
        foreach (var page in pages)
        {
            tops.Add(top);
            top += page.Height * _scale + Gap;
        }

        _tops = tops.ToImmutable();
        Height = top;
    }

    public double Width { get; }

    public double Height { get; }

    /// <summary>The zoom at which the widest page fills the width.</summary>
    public static double ZoomToFit(ImmutableArray<PageSize> pages, double width) =>
        Math.Max(0.1, (width - 2 * Gap) / (pages.Max(page => page.Width) * UnitsAPoint));

    /// <summary>Where a page is.</summary>
    public PageRect PlaceOf(int page)
    {
        var size = _pages[page - 1];
        var left = (Width - size.Width * _scale) / 2;
        var top = _tops[page - 1];
        return new(left, top, left + size.Width * _scale, top + size.Height * _scale);
    }

    /// <summary>Where a part of a page is.</summary>
    public PageRect PlaceOf(int page, PageRect part)
    {
        var place = PlaceOf(page);
        return new(
            place.Left + part.Left * _scale, place.Top + part.Top * _scale,
            place.Left + part.Right * _scale, place.Top + part.Bottom * _scale);
    }

    /// <summary>The page at a height, or the next when it is between two.</summary>
    public int PageAt(double y)
    {
        // Searched by halves: a thesis has hundreds.
        var (from, to) = (1, _pages.Length);
        while (from < to)
        {
            var middle = (from + to) / 2;
            if (PlaceOf(middle).Bottom < y)
                from = middle + 1;
            else
                to = middle;
        }

        return from;
    }

    /// <summary>A place on screen as one on a page, which may be past its edge.</summary>
    public PagePoint PointOn(int page, double x, double y)
    {
        var place = PlaceOf(page);
        return new((x - place.Left) / _scale, (y - place.Top) / _scale);
    }

    /// <summary>
    /// The page being read in a window onto the pages, and how far down it the
    /// window begins, which is less than 0 when that is above it.
    /// </summary>
    public (int Page, double Down) PlaceIn(double top, double height)
    {
        // The one a third down: a strip of the page before is no reading, and
        // neither is the start of the next at the bottom. A short last page can
        // never come that high.
        var page = top + height >= Height - 1 ? _pages.Length : PageAt(top + height / 3);
        var place = PlaceOf(page);
        return (page, (top - place.Top) / place.Height);
    }

    /// <summary>The height on screen of a place in the paper.</summary>
    public double HeightOf(int page, double down)
    {
        var place = PlaceOf(page);
        return place.Top + down * place.Height;
    }
}
