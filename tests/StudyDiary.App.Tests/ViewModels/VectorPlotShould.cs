// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class VectorPlotShould
{
    [Fact]
    public void KnowTheDirectionAndTheStrengthAtAPlace()
    {
        var vector = Field("3", "-4y").VectorAt(0, 1)!.Value;

        Assert.Equal((3, -4, 5), (vector.X, vector.Y, vector.Strength));
    }

    [Fact]
    public void StandInTheMiddleOfEachSquare()
    {
        var vectors = Field("1", "0").Vectors(4, 2);

        Assert.Equal(8, vectors.Length);
        Assert.Equal((-1.5, -1), (vectors[0].At.X, vectors[0].At.Y));
        Assert.Equal((1.5, 1), (vectors[^1].At.X, vectors[^1].At.Y));
    }

    // In the middle of a whirl nothing points anywhere.
    [Fact]
    public void LeaveOutThoseOfNoStrength()
    {
        Assert.Equal(8, Field("-y", "x").Vectors(3, 3).Length);
        Assert.Equal(6, Field("1/x", "0").Vectors(3, 3).Length);
        Assert.Empty(Field("0", "0").Vectors(3, 3));
    }

    [Theory]
    [InlineData("-y", "x", 2.83, 2.83)]
    [InlineData("x/(x²+y²)^1.5", "y/(x²+y²)^1.5", 1, 50)]
    public void KnowTheStrongestUnlessThatIsInfinite(string x, string y, double from, double to) =>
        Assert.InRange(Field(x, y).Strongest, from - 0.01, to + 0.01);

    [Fact]
    public void ReadTheStrengthAtAPlace() =>
        Assert.Equal("x = 1.00    y = 0    strength = 5.00", Field("3x", "4").ReadingAt(1, 0));

    private static VectorPlot Field(string x, string y)
    {
        var plot = GraphPlot.Of(Graph.Square(GraphKind.Vectors, "2", x, y), out var problem);

        Assert.Null(problem);
        return Assert.IsType<VectorPlot>(plot);
    }
}
