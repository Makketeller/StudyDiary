// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class FieldPlotShould
{
    [Fact]
    public void KnowTheHeightAtEveryCorner()
    {
        var plot = Field("x + 10y", "1");

        Assert.Equal(-11, plot.HeightAt(0, 0), 1e-9);
        Assert.Equal(-9, plot.HeightAt(plot.Cells, 0), 1e-9);
        Assert.Equal(9, plot.HeightAt(0, plot.Cells), 1e-9);
        Assert.Equal((-11, 11), (plot.Lowest, plot.Highest));
    }

    [Theory]
    [InlineData("x² - y²", true, -1, 1)]
    [InlineData("x² + y²", false, 0, 2)]
    // A little below 0 is not worth a colour of its own.
    [InlineData("x² + y² - 0.1", false, -0.1, 1.9)]
    // 0 stays in the middle.
    [InlineData("x² - 0.5y²", true, -1, 1)]
    public void TakeTwoColoursOnlyForTwoSides(string formula, bool hasTwoSides, double first, double last)
    {
        var plot = Field(formula, "1");

        Assert.Equal(hasTwoSides, plot.HasTwoSides);
        Assert.Equal(first, plot.FirstColour, 1e-9);
        Assert.Equal(last, plot.LastColour, 1e-9);
    }

    // It covers so little of the map that it would pass for an infinity.
    [Theory]
    [InlineData("exp(-(x²+y²)/0.01)")]
    [InlineData("1/(1 + 1000(x²+y²))")]
    public void ShowANarrowHillWhole(string formula) => Assert.Equal(1, Field(formula, "5").Highest, 1e-9);

    [Theory]
    [InlineData("1/(x²+y²)")]
    [InlineData("1/√((x-0.123)²+y²)")]
    [InlineData("1/((x-0.123)(y-0.2))")]
    public void NotBeFlattenedByInfinity(string formula) => Assert.InRange(Field(formula, "5").Highest, 0.1, 100);

    // 0/0 along two whole lines.
    [Fact]
    public void FillHolesThatHaveTheSameOnBothSides()
    {
        var plot = Field("(sin(x)/x)² (sin(y)/y)²", "7");
        var middle = plot.Cells / 2;

        Assert.Equal(1, plot.HeightAt(middle, middle), 1e-3);
        for (var i = 0; i <= plot.Cells; i++)
            Assert.False(double.IsNaN(plot.HeightAt(middle, i)) || double.IsNaN(plot.HeightAt(i, middle)));
    }

    [Fact]
    public void LeaveAGapWhereThereIsNoValue()
    {
        var plot = Field("√(1 - x² - y²)", "2");

        Assert.True(double.IsNaN(plot.HeightAt(0, 0)));
        Assert.Equal((0, 1), (Math.Round(plot.Lowest, 1), plot.Highest));
    }

    [Fact]
    public void DrawContoursThroughPlacesOfTheSameHeight()
    {
        var plot = Field("x² + y²", "2");
        var heights = plot.ColourMarks(8).Select(mark => mark.At).ToList();

        Assert.NotEmpty(plot.Contours);
        Assert.All(plot.Contours, line =>
        {
            var height = line.From.X * line.From.X + line.From.Y * line.From.Y;
            Assert.True(heights.Min(at => Math.Abs(at - height)) < 0.002);
        });
    }

    // From -∞ to ∞ there is no slope to draw them on.
    [Fact]
    public void NotDrawContoursAlongAnEdge() =>
        Assert.DoesNotContain(Field("1/(x - 0.013)", "1").Contours, line => Math.Abs(line.From.X - 0.013) < 0.01);

    [Fact]
    public void HaveNoContoursWhereNoneAreWanted()
    {
        Assert.Empty(Field("x y", "1", GraphKind.Surface).Contours);
        Assert.Empty(((FieldPlot)GraphPlot.Of(Graph.Square(GraphKind.Map, "1", "x y") with { HasContours = false }, out _)!).Contours);
    }

    [Theory]
    [InlineData("5", 2.5, 7.5)]
    [InlineData("0", -1, 1)]
    public void GiveAFlatFieldSomeHeight(string formula, double lowest, double highest) =>
        Assert.Equal((lowest, highest), Field(formula, "1") is var plot ? (plot.Lowest, plot.Highest) : default);

    [Fact]
    public void ReadTheHeightAtAPlace()
    {
        Assert.Equal("x = 0.500    y = −2.00    z = 4.25", Field("x² + y²", "3").ReadingAt(0.5, -2));
        Assert.Equal("x = 0    y = 0", Field("1/x", "3").ReadingAt(0, 0));
        // On a surface nobody can say which place is meant.
        Assert.Null(Field("x", "3", GraphKind.Surface).ReadingAt(0, 0));
    }

    [Theory]
    [InlineData("ln(-1)", "ln(-1) has no value for these x and y.")]
    [InlineData("1e308(x+y)", "Its values are too large to draw.")]
    public void SayWhyThereIsNothingToDraw(string formula, string problem)
    {
        Assert.Null(GraphPlot.Of(Graph.Square(GraphKind.Map, "5", formula), out var said));
        Assert.Equal(problem, said);
    }

    [Fact]
    public void SayWhatIsWrongWithWhereYBegins()
    {
        Assert.Null(GraphPlot.Of(Graph.Square(GraphKind.Map, "5", "x") with { ToY = "" }, out var problem));
        Assert.Equal("Where y begins and ends has to be a number.", problem);
    }

    private static FieldPlot Field(string formula, string far, GraphKind kind = GraphKind.Map)
    {
        var plot = GraphPlot.Of(Graph.Square(kind, far, formula), out var problem);

        Assert.Null(problem);
        return Assert.IsType<FieldPlot>(plot);
    }
}
