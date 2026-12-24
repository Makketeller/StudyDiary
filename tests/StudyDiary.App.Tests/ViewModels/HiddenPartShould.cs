// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class HiddenPartShould
{
    [Theory]
    [InlineData(10, 20, 40, 60)]
    [InlineData(40, 60, 10, 20)]
    [InlineData(10, 60, 40, 20)]
    public void LieBetweenTwoCornersWhicheverTheyAre(double x1, double y1, double x2, double y2) =>
        Assert.Equal(new HiddenPart(10, 20, 30, 40), HiddenPart.Between(x1, y1, x2, y2));

    [Fact]
    public void EndWhereTheFigureEnds() =>
        Assert.Equal(new HiddenPart(0, 90, 50, 10), HiddenPart.Between(-20, 90, 50, 130));

    [Theory]
    [InlineData(-5, 95, 0, 80)]
    [InlineData(80, -1, 70, 0)]
    [InlineData(12.34, 5, 12.3, 5)]
    public void KeepItsSizeWhenMovedToTheEdge(double left, double top, double expectedLeft, double expectedTop) =>
        Assert.Equal(
            new HiddenPart(expectedLeft, expectedTop, 30, 20),
            new HiddenPart(10, 10, 30, 20).MovedTo(left, top));

    [Fact]
    public void BeWrittenAsPercentWithAPoint()
    {
        HiddenPart[] parts = [new(12.5, 30, 20, 8), new(40, 50, 10, 5)];

        Assert.Equal("hidden: 12.5 30 20 8, 40 50 10 5", HiddenPartsText.Write(parts));
        Assert.Equal(parts, HiddenPartsText.Read(HiddenPartsText.Write(parts)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("A phase diagram")]
    [InlineData("hidden:")]
    [InlineData("hidden: 1 2 3")]
    [InlineData("hidden: 1 2 3 4 5")]
    [InlineData("hidden: 1 2 0 4")]
    [InlineData("hidden: 1 2 -3 4")]
    [InlineData("hidden: 120 2 3 4")]
    [InlineData("hidden: NaN 2 3 4")]
    [InlineData("hidden: a b c d")]
    public void NotBeReadFromAnythingElse(string? title) => Assert.Empty(HiddenPartsText.Read(title));

    // A slip in a file changed by hand must not uncover the rest.
    [Fact]
    public void StillBeReadBesideOneThatCannotBe() =>
        Assert.Equal([new HiddenPart(5, 6, 7, 8)], HiddenPartsText.Read("hidden: 1 2 x 4, 5 6 7 8"));
}
