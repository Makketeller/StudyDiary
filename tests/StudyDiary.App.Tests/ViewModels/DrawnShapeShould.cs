// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class DrawnShapeShould
{
    private static readonly InkPoint[] Across = [new(0, 50), new(100, 50)];
    private static readonly InkPoint[] Down = [new(50, 0), new(50, 100)];

    [Fact]
    public void BeTheSameForTheSameDrawing() =>
        Assert.Equal(1, DrawnShape.Of([Across, Down]).LikenessTo(DrawnShape.Of([Across, Down])), tolerance: 0.02);

    [Fact]
    public void NotCareAboutSizeOrPlace()
    {
        InkPoint[] Moved(InkPoint[] stroke) => [.. stroke.Select(point => new InkPoint(point.X / 7 + 300, point.Y / 7 - 20))];

        Assert.Equal(1, DrawnShape.Of([Across, Down]).LikenessTo(DrawnShape.Of([Moved(Across), Moved(Down)])), tolerance: 0.02);
    }

    [Fact]
    public void NotCareAboutTheOrderOrDirectionOfTheStrokes() =>
        Assert.Equal(1, DrawnShape.Of([Across, Down]).LikenessTo(DrawnShape.Of([[.. Down.Reverse()], [.. Across.Reverse()]])), tolerance: 0.02);

    [Fact]
    public void NotCareHowFastItWasDrawn()
    {
        InkPoint[] slowAtFirst = [new(0, 50), new(1, 50), new(2, 50), new(3, 50), new(100, 50)];

        Assert.Equal(1, DrawnShape.Of([Across, Down]).LikenessTo(DrawnShape.Of([slowAtFirst, Down])), tolerance: 0.02);
    }

    [Fact]
    public void TellALineAcrossFromALineDown() =>
        Assert.InRange(DrawnShape.Of([Across]).LikenessTo(DrawnShape.Of([Down])), 0, 0.2);

    [Fact]
    public void TakeASinglePointAndNothingAtAll()
    {
        Assert.Equal(1, DrawnShape.Of([[new(5, 5)]]).LikenessTo(DrawnShape.Of([[new(9, 9)]])), tolerance: 0.02);
        Assert.Equal(0, DrawnShape.Of([]).LikenessTo(DrawnShape.Of([Across])));
    }
}
