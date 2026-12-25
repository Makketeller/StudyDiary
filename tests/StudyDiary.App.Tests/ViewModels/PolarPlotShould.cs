// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class PolarPlotShould
{
    [Fact]
    public void GoAroundTheMiddle()
    {
        var plot = Polar("2");

        Assert.Equal(2, plot.Radius, 1e-9);
        Assert.All(plot.Curves[0].Lines.Single(), point => Assert.Equal(4, point.X * point.X + point.Y * point.Y, 1e-9));
    }

    // As on paper. A quarter turn of a negative cosine lies at the lower left.
    [Fact]
    public void ShowLessThanNothingOnTheOtherSide() =>
        Assert.All(Polar("-cos(θ)", "π/2").Curves[0].Lines.Single(), point => Assert.True(point.X <= 1e-9 && point.Y <= 1e-9));

    [Theory]
    [InlineData("cos(3θ)", 1, "0.2 0.4 0.6 0.8 1.0")]
    [InlineData("1 - sin(θ)", 2, "0.5 1.0 1.5 2.0")]
    [InlineData("70", 80, "20 40 60 80")]
    public void HaveRoundNumbersOnItsRings(string formula, double radius, string rings)
    {
        var plot = Polar(formula);

        Assert.Equal(radius, plot.Radius, 1e-9);
        Assert.Equal(rings, string.Join(' ', plot.Rings.Select(ring => ring.Text)));
    }

    // A parabola, whose far end is infinitely far away.
    [Fact]
    public void NotBeFlattenedByInfinity() => Assert.InRange(Polar("1/(1 + cos(θ))").Radius, 1, 200);

    [Fact]
    public void ReadAnAngleAndADistance()
    {
        var plot = Polar("2");

        Assert.Equal("θ = 90°    r = 1.00", plot.ReadingAt(0, 1));
        Assert.Equal("θ = 0°    r = 1.00", plot.ReadingAt(1, -1e-9));
        Assert.Equal("θ = 270°    r = 1.50", plot.ReadingAt(0, -1.5));
        Assert.Null(plot.ReadingAt(2, 2));
    }

    [Fact]
    public void SayWhenItHasNoValue()
    {
        Assert.Null(GraphPlot.Of(new(["ln(-1)"], "0", "1") { Kind = GraphKind.Polar }, out var problem));
        Assert.Equal("ln(-1) has no value for these θ.", problem);
    }

    private static PolarPlot Polar(string formula, string to = "2π")
    {
        var plot = GraphPlot.Of(new([formula], "0", to) { Kind = GraphKind.Polar }, out var problem);

        Assert.Null(problem);
        return Assert.IsType<PolarPlot>(plot);
    }
}
