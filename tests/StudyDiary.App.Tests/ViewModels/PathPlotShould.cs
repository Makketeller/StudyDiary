// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class PathPlotShould
{
    [Fact]
    public void GoWhereBothFormulasSay()
    {
        var plot = Path("2cos(t)", "sin(t)", "2π");

        var line = Assert.Single(Assert.Single(plot.Curves).Lines);
        Assert.All(line, point => Assert.Equal(1, point.X * point.X / 4 + point.Y * point.Y, 1e-9));
        Assert.InRange(plot.Right, 2, 2.5);
        Assert.InRange(plot.Top, 1, 1.25);
        Assert.Equal((2, 0), (line[0].X, line[0].Y));
        Assert.Equal(2, line[^1].X, 1e-9);
        // Its points are as near to each other as a screen can show, and no nearer.
        Assert.InRange(line.Length, 500, 6000);
    }

    [Fact]
    public void SayWhichWayItGoes()
    {
        var plot = Path("t", "0", "1");

        Assert.Equal(3, plot.Heads.Length);
        Assert.All(plot.Heads, head => Assert.True(head.To.X > head.From.X));
    }

    // With no arrowheads, and without looking for them for ever.
    [Fact]
    public void ShowSomethingThatStandsStill()
    {
        var plot = Path("1", "2", "1");

        Assert.Empty(plot.Heads);
        Assert.True(plot.Left < 1 && plot.Right > 1 && plot.Bottom < 2 && plot.Top > 2);
    }

    [Fact]
    public void NotJoinWhatIsApart() => Assert.Equal(2, Path("t - 1", "1/(t - 1)", "2").Curves[0].Lines.Length);

    [Fact]
    public void NeedBothFormulas()
    {
        Assert.Null(GraphPlot.Of(new(["t"], "0", "1") { Kind = GraphKind.Path }, out var problem));
        Assert.Equal("It needs two formulas.", problem);

        Assert.Null(GraphPlot.Of(new(["t", "ln(-t)"], "0", "1") { Kind = GraphKind.Path }, out problem));
        Assert.Equal("t and ln(-t) has no value for these t.", problem);
    }

    private static PlanePlot Path(string x, string y, string to)
    {
        var plot = GraphPlot.Of(new([x, y], "0", to) { Kind = GraphKind.Path }, out var problem);

        Assert.Null(problem);
        return Assert.IsType<PlanePlot>(plot);
    }
}
