// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>A surface, dot by dot, and from where it is seen.</summary>
public class SurfaceDrawingShould
{
    private const int Size = 200;

    private static readonly GraphColours Colours = new(0xFF0B6B57, 0xFFFFFFFF);

    [Fact]
    public void FillTheFloorOfItsBoxAndNothingAround()
    {
        var dots = Draw("5", turn: 0, tilt: SurfaceEye.MostTilt);

        Assert.NotEqual(0u, dots[Size * Size / 2 + Size / 2]);
        Assert.Equal(0u, dots[0]);
        // Nearly from above it is a square, 2 out of 2√2 wide.
        Assert.InRange(dots.Count(dot => dot != 0) / (double)(Size * Size), 0.4, 0.5);
    }

    // A ridge in front, and a valley behind it that has another colour.
    [Fact]
    public void HideWhatIsBehind()
    {
        Assert.Equal(0, Valley(turn: 0));
        Assert.True(Valley(turn: 180) > 1000);

        // Blue is what lies low.
        static int Valley(double turn) => Draw("exp(-30(y+0.5)²) - exp(-30(y-0.5)²)", turn, tilt: 25)
            .Count(dot => (dot & 0xFF) > (dot >> 16 & 0xFF) + 100);
    }

    [Fact]
    public void LeaveHolesWhereThereIsNoValue()
    {
        var whole = Draw("0 x", 30, 60).Count(dot => dot != 0);
        var half = Draw("0√x", 30, 60).Count(dot => dot != 0);

        Assert.InRange(half / (double)whole, 0.45, 0.55);
    }

    // It is cut off at the top of its box, and does not stick out.
    [Fact]
    public void EndAtItsBox()
    {
        var eye = new SurfaceEye(30, 30, Size, Size, 0, 0);
        var highest = new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) }.Min(corner => eye.See(corner.Item1, corner.Item2, SurfaceEye.Ceiling).Y);

        var dots = Draw("1/(x²+y²)", 30, 30);

        Assert.InRange(Array.FindIndex(dots, dot => dot != 0) / Size, highest - 1, Size);
    }

    [Fact]
    public void DrawLinesOnTheSurface()
    {
        var plain = Draw("x + y", 30, 40);
        var lined = Draw("x + y", 30, 40, lineWidth: 1);

        Assert.Equal(plain.Count(dot => dot != 0), lined.Count(dot => dot != 0));
        Assert.InRange(plain.Zip(lined).Count(pair => pair.First != pair.Second), 500, 12_000);
    }

    [Fact]
    public void DrawTheSameAgainWithTheSameMemory()
    {
        var drawing = new SurfaceDrawing();
        var first = Draw("x y", 30, 40, drawing: drawing);
        Draw("x", 100, 20, drawing: drawing);

        Assert.Equal(first, Draw("x y", 30, 40, drawing: drawing));
    }

    // The eye

    [Theory]
    [InlineData(0, -1, 1)]
    [InlineData(100, -1, -1)]
    [InlineData(200, 1, -1)]
    [InlineData(300, 1, 1)]
    public void KnowWhichWallsAreBehind(double turn, int wallX, int wallY)
    {
        var eye = new SurfaceEye(turn, 30, Size, Size, 0, 0);

        Assert.Equal((wallX, wallY), (eye.BackWallX, eye.BackWallY));
        Assert.True(eye.See(wallX, 0, 0).Near <= eye.See(-wallX, 0, 0).Near);
        Assert.True(eye.See(0, wallY, 0).Near <= eye.See(0, -wallY, 0).Near);
    }

    [Fact]
    public void KeepTheBoxInsideThePictureHoweverItIsTurned()
    {
        for (var turn = 0; turn < 360; turn += 15)
        {
            foreach (var tilt in new[] { 0, 30, 60, 90 })
            {
                var eye = new SurfaceEye(turn, tilt, 300, Size, 20, 10);
                foreach (var (x, y, z) in new[] { (-1, -1, -1), (-1, 1, 1), (1, -1, 1), (1, 1, -1), (1, 1, 1), (-1, -1, 1) })
                {
                    var (atX, atY, _) = eye.See(x, y, z * SurfaceEye.Ceiling);
                    Assert.InRange(atX, 19.999, 280.001);
                    Assert.InRange(atY, 9.999, 190.001);
                }
            }
        }
    }

    // A map

    [Fact]
    public void PutTheHighYOfAMapAtTheTop()
    {
        var plot = Plot("y", GraphKind.Map);
        var dots = new uint[20 * 10];
        MapDrawing.Draw(dots, 20, 10, plot, Colours.TwoSides);

        Assert.All(dots[..20], dot => Assert.Equal(dots[0], dot));
        Assert.True((dots[0] >> 16 & 0xFF) > (dots[0] & 0xFF));
        Assert.True((dots[^1] >> 16 & 0xFF) < (dots[^1] & 0xFF));
    }

    [Fact]
    public void LeaveAMapOpenWhereThereIsNoValue()
    {
        var dots = new uint[20];
        MapDrawing.Draw(dots, 20, 1, Plot("√x", GraphKind.Map), Colours.OneSide);

        Assert.All(dots[..9], dot => Assert.Equal(0u, dot));
        Assert.All(dots[11..], dot => Assert.NotEqual(0u, dot));
    }

    private static uint[] Draw(string formula, double turn, double tilt, double lineWidth = 0, SurfaceDrawing? drawing = null)
    {
        var plot = Plot(formula, GraphKind.Surface);
        var dots = new uint[Size * Size];
        (drawing ?? new()).Draw(dots, Size, Size, plot, new(turn, tilt, Size, Size, 0, 0), Colours.For(plot), lineWidth);
        return dots;
    }

    private static FieldPlot Plot(string formula, GraphKind kind)
    {
        var plot = GraphPlot.Of(Graph.Square(kind, "1", formula), out var problem);

        Assert.Null(problem);
        return Assert.IsType<FieldPlot>(plot);
    }
}
