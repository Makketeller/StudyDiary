// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class GraphPlotShould
{
    [Fact]
    public void ShowAWaveFromItsLowestToItsHighest()
    {
        var plot = Plot("-10", "10", "sin(x)");

        Assert.Equal((-10, 10), (plot.Left, plot.Right));
        Assert.InRange(plot.Top, 1.05, 1.2);
        Assert.InRange(plot.Bottom, -1.2, -1.05);
        var line = Assert.Single(plot.Curves[0].Lines);
        Assert.Equal((-10, 10), (line[0].X, line[^1].X));
    }

    // 0/0 there, but people draw the curve through.
    [Fact]
    public void DrawThroughAHoleInACurve()
    {
        var plot = Plot("-15", "15", "sin(x)/x");

        Assert.Single(plot.Curves[0].Lines);
        Assert.InRange(plot.Top, 1.05, 1.2);
        Assert.InRange(plot.Bottom, -0.4, -0.2);
    }

    [Theory]
    [InlineData("1/x", "-5", "5", 2)]
    [InlineData("tan(x)", "-π", "π", 3)]
    [InlineData("1/(x²-1)", "-3", "3", 3)]
    [InlineData("ln(x)", "-5", "5", 1)]
    [InlineData("sqrt(x)", "-5", "5", 1)]
    [InlineData("sqrt(x²-1)", "-5", "5", 2)]
    [InlineData("|x|/x", "-5", "5", 2)]
    public void NotJoinWhatIsApart(string formula, string from, string to, int pieces) =>
        Assert.Equal(pieces, Plot(from, to, formula).Curves[0].Lines.Length);

    [Theory]
    [InlineData("1/x", 100)]
    [InlineData("tan(x)", 100)]
    [InlineData("1/x²", 1000)]
    [InlineData("1/(x-1.234)", 100)]
    public void NotBeFlattenedByInfinity(string formula, double highest)
    {
        var plot = Plot("-5", "5", formula);

        Assert.InRange(plot.Top, 0.5, highest);
    }

    [Theory]
    [InlineData("1/(1+(x/0.01)²)", 1)]
    [InlineData("exp(-(x/0.005)²)", 1)]
    [InlineData("exp(x)", 148)]
    [InlineData("x^8", 390625)]
    public void ShowAHighTopWhole(string formula, double top) =>
        Assert.InRange(Plot("-5", "5", formula).Top, top, top * 1.1);

    // It is many times higher than its neighbours in one way: they are almost 0 too.
    [Fact]
    public void ShowATopThatIsNearlyZeroWhole() =>
        Assert.InRange(Plot("-3", "3", "exp(-((x-0.0001)/0.01)²) - 1").Top, 0, 0.1);

    // With fewer points than turns it would look like a slow one.
    [Fact]
    public void ShowAFastWaveAsFast()
    {
        var points = Plot("0", "100", "sin(20x)").Curves[0].Lines.Single();

        var turns = points.Zip(points.Skip(1)).Count(pair => pair.First.Y < 0 != pair.Second.Y < 0);
        Assert.InRange(turns, 600, 640);
    }

    [Theory]
    [InlineData("5", 2.5, 7.5)]
    [InlineData("0", -1, 1)]
    [InlineData("-3", -4.5, -1.5)]
    public void GiveAFlatLineSomeRoom(string formula, double bottom, double top)
    {
        var plot = Plot("0", "1", formula);

        Assert.InRange(plot.Bottom, bottom - 1, bottom);
        Assert.InRange(plot.Top, top, top + 1);
    }

    [Fact]
    public void ShowAllCurvesAtOnce()
    {
        var plot = Plot("-3", "3", "x²", "x - 5", "cos(x)");

        Assert.Equal(["x²", "x - 5", "cos(x)"], plot.Curves.Select(curve => curve.Formula));
        Assert.InRange(plot.Top, 9, 11);
        Assert.InRange(plot.Bottom, -10, -8);
    }

    [Theory]
    [InlineData("x", "1", "1", "x has to end at a larger number than it begins with.")]
    [InlineData("x", "2", "1", "x has to end at a larger number than it begins with.")]
    [InlineData("x", "", "1", "Where x begins and ends has to be a number.")]
    [InlineData("x", "0", "x", "Where x begins and ends has to be a number.")]
    [InlineData("ln(x)", "-5", "-1", "ln(x) has no value for these x.")]
    [InlineData("x +", "0", "1", "The formula is not finished.")]
    [InlineData("exp(x)", "709", "720", "Its values are too large to draw.")]
    [InlineData("exp(x)", "0", "700", null)]
    [InlineData("1e308x", "-1", "1", "Its values are too large to draw.")]
    public void SayWhyThereIsNothingToDraw(string formula, string from, string to, string? problem)
    {
        var plot = GraphPlot.Of(new([formula], from, to), out var said);

        Assert.Equal(problem is null, plot is not null);
        Assert.Equal(problem, said);
    }

    [Fact]
    public void SayThatAGraphWithoutAFormulaHasNone()
    {
        Assert.Null(GraphPlot.Of(new([], "0", "1"), out var problem));
        Assert.Equal("It has no formula.", problem);
    }

    // A graph is drawn while its formula is typed.
    [Fact]
    public void DrawFewPointsForAnyCurve()
    {
        foreach (var formula in new[] { "sin(x)", "tan(50x)", "sin(1/x)", "1/x", "x^0.5" })
            Assert.InRange(Plot("-10", "10", formula).Curves[0].Lines.Sum(line => line.Length), 2, 20_001);
        Assert.InRange(Plot("-10", "10", "sin(x)").Curves[0].Lines.Single().Length, 800, 3300);
    }

    [Theory]
    [InlineData("-10", "10", 10, "−10 −8 −6 −4 −2 0 2 4 6 8 10")]
    [InlineData("0", "1", 5, "0.0 0.2 0.4 0.6 0.8 1.0")]
    [InlineData("0", "5e-9", 5, "0 1×10⁻⁹ 2×10⁻⁹ 3×10⁻⁹ 4×10⁻⁹ 5×10⁻⁹")]
    [InlineData("0", "2e6", 4, "0 5×10⁵ 1.0×10⁶ 1.5×10⁶ 2.0×10⁶")]
    [InlineData("100", "101", 2, "100.0 100.5 101.0")]
    public void PutRoundNumbersAtTheEdge(string from, string to, int about, string marks) =>
        Assert.Equal(marks.Replace("0.0 0.2", "0 0.2"), string.Join(' ', Plot(from, to, "x").MarksAcross(about).Select(mark => mark.Text)));

    // Nearer to each other than a double can count.
    [Fact]
    public void NotEndWithoutEndFarFromZero() =>
        Assert.InRange(Plot("1e17", "1e17+100", "x").MarksAcross(5).Length, 0, 15);

    // Axes that go by powers of ten

    [Fact]
    public void MakeALineOfAPowerOnLogarithmicAxes()
    {
        var plot = Logarithmic("x^-2", "0.1", "1000");

        Assert.Equal((-1, 3), (plot.Left, plot.Right));
        Assert.All(plot.Curves[0].Lines.Single(), point => Assert.Equal(-2 * point.X, point.Y, 1e-9));
        Assert.False(plot.HasZeroAcross || plot.HasZeroUp);
    }

    [Theory]
    [InlineData("0.1", "1000", 10, "0.1 1 10 100 10³")]
    [InlineData("1", "100", 10, "1 2 5 10 20 50 100")]
    [InlineData("1", "1e12", 5, "1 10³ 10⁶ 10⁹ 10¹²")]
    [InlineData("2", "4", 4, "2.0 2.5 3.0 3.5 4.0")]
    public void PutPowersOfTenAtTheEdge(string from, string to, int about, string marks) =>
        Assert.Equal(marks, string.Join(' ', Logarithmic("x", from, to).MarksAcross(about).Select(mark => mark.Text)));

    [Theory]
    [InlineData("x", "0", "A logarithmic axis has no place for 0. Let x begin a little above it.")]
    [InlineData("-x", "1", "-x is never above 0, and a logarithmic axis has only that.")]
    [InlineData("ln(-x)", "1", "ln(-x) has no value for these x.")]
    public void SayWhatALogarithmicAxisCanNotShow(string formula, string from, string problem)
    {
        Assert.Null(GraphPlot.Of(new([formula], from, "10") { IsLogAcross = true, IsLogUp = true }, out var said));
        Assert.Equal(problem, said);
    }

    [Fact]
    public void LeaveOutWhatIsNotAboveZeroOnALogarithmicAxis() =>
        Assert.True(Logarithmic("sin(x)", "0.1", "20").Curves[0].Lines.Length >= 3);

    [Fact]
    public void ReadTheNumbersAtAPlace()
    {
        Assert.Equal("x = 2.00    y = 4.00", Plot("-3", "3", "x²").ReadingAt(2, 0));
        // Which of the two, nobody can say.
        Assert.Equal("x = 2.00", Plot("-3", "3", "x²", "x").ReadingAt(2, 0));
        Assert.Equal("x = 100    y = 10000", Logarithmic("x²", "1", "1000").ReadingAt(2, 0));
        Assert.Equal("x = −1.00", Plot("-3", "3", "√x").ReadingAt(-1, 0));
    }

    [Fact]
    public void CountWithTheNumbersOfItsLetters()
    {
        var graph = new Graph(["a x"], "0", "1") { Letters = [new('a', "2π")] };

        var plot = Assert.IsType<PlanePlot>(GraphPlot.Of(graph, out _));
        Assert.Equal(2 * Math.PI, plot.Curves[0].Lines[0][^1].Y, 1e-9);
        Assert.Null(GraphPlot.Of(graph with { Letters = [new('a', "two")] }, out var problem));
        Assert.Equal("“a” has to be a number.", problem);
    }

    [Fact]
    public void SayThatItIsTooOldForAKindFromLater()
    {
        Assert.Null(GraphPlot.Of(GraphText.Read("kind=globe;y=x"), out var problem));
        Assert.Equal("This kind of graph needs a newer version of the app.", problem);
    }

    private static PlanePlot Logarithmic(string formula, string from, string to)
    {
        var plot = GraphPlot.Of(new([formula], from, to) { IsLogAcross = true, IsLogUp = true }, out var problem);

        Assert.Null(problem);
        return Assert.IsType<PlanePlot>(plot);
    }

    private static PlanePlot Plot(string from, string to, params string[] formulas)
    {
        var plot = GraphPlot.Of(new([.. formulas], from, to), out var problem);

        Assert.Null(problem);
        return Assert.IsType<PlanePlot>(plot);
    }
}
