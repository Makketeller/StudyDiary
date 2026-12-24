// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Collections.Immutable;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class PageLayoutShould
{
    // At a zoom of 0.75 a point is one unit, so the numbers stay the page's own.
    private const double PointForUnit = 0.75;

    private static readonly ImmutableArray<PageSize> Pages = [new(600, 800), new(800, 600), new(600, 800)];

    private static PageLayout ALayout(double width = 1000) => new(Pages, PointForUnit, width);

    [Fact]
    public void PutThePagesUnderEachOtherInTheMiddle()
    {
        var layout = ALayout();

        Assert.Equal(new PageRect(200, 16, 800, 816), layout.PlaceOf(1));
        Assert.Equal(new PageRect(100, 832, 900, 1432), layout.PlaceOf(2));
        Assert.Equal(1000, layout.Width);
        Assert.Equal(1448 + 800 + 16, layout.Height);
    }

    [Fact]
    public void GrowWiderThanTheWindowForAWidePage() =>
        Assert.Equal(800 + 2 * 16, ALayout(width: 300).Width);

    [Fact]
    public void FillTheWidthWithTheWidestPage()
    {
        var zoom = PageLayout.ZoomToFit(Pages, width: 832);

        Assert.Equal(PointForUnit, zoom, precision: 6);
    }

    [Theory]
    [InlineData(-50, 1)]
    [InlineData(500, 1)]
    [InlineData(820, 2)] // between two pages
    [InlineData(1000, 2)]
    [InlineData(9999, 3)]
    public void KnowThePageAtAHeight(double y, int page) => Assert.Equal(page, ALayout().PageAt(y));

    [Fact]
    public void TurnAPlaceOnScreenIntoOneOnThePageAndBack()
    {
        var layout = new PageLayout(Pages, zoom: 1.5, width: 2000);
        var part = new PageRect(10, 20, 110, 220);

        var place = layout.PlaceOf(2, part);

        var (left, top) = layout.PointOn(2, place.Left, place.Top);
        Assert.Equal(10, left, precision: 6);
        Assert.Equal(20, top, precision: 6);
        Assert.Equal(100 * 1.5 * PageLayout.UnitsAPoint, place.Width, precision: 6);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(400, 1)]
    [InlineData(790, 2)] // only a strip of page 1 is left
    [InlineData(1664, 3)] // at the very end
    public void NameThePageBeingRead(double top, int page) =>
        Assert.Equal(page, ALayout().PlaceIn(top, height: 600).Page);

    [Theory]
    [InlineData(0)]
    [InlineData(123)]
    [InlineData(825)]
    [InlineData(1500)]
    public void ComeBackToTheSameHeight(double top)
    {
        var layout = ALayout();

        var (page, down) = layout.PlaceIn(top, height: 600);

        Assert.Equal(top, layout.HeightOf(page, down), precision: 6);
    }

    // The place is a part of the page, so it holds at any size.
    [Fact]
    public void ComeBackToTheSameLineAtAnotherZoom()
    {
        var (page, down) = ALayout().PlaceIn(832 + 300, height: 600);

        var larger = new PageLayout(Pages, 2 * PointForUnit, width: 2000);

        Assert.Equal(larger.PlaceOf(2).Top + 600, larger.HeightOf(page, down), precision: 6);
    }
}
