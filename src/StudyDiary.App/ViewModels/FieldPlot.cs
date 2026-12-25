// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A height for every x and y, on a fine grid. A map shows it as colours, and
/// a surface as a landscape.
/// </summary>
public sealed class FieldPlot : GraphPlot
{
    // Every line of the grid across is worked out on its own, so this many
    // cost a few milliseconds. A surface is turned, and has to be drawn again
    // and again.
    private const int MapCells = 400, SurfaceCells = 120, SmallCells = 60;

    // Contours look smooth with far fewer.
    private const int ContourCells = 100;

    private readonly Func<double, double, double> _function;
    private readonly double[] _heights;

    private FieldPlot(
        Func<double, double, double> function, double[] heights, int cells,
        (double Low, double High) x, (double Low, double High) y, (double Low, double High) z, bool isSurface)
    {
        (_function, _heights, Cells, IsSurface) = (function, heights, cells, isSurface);
        (Left, Right, Bottom, Top, Lowest, Highest) = (x.Low, x.High, y.Low, y.High, z.Low, z.High);

        // One that goes about as far below 0 as above it gets two colours,
        // with 0 in the middle between them.
        var farthest = Math.Max(-Lowest, Highest);
        HasTwoSides = Lowest < 0 && Highest > 0 && Math.Min(-Lowest, Highest) > farthest / 4;
        (FirstColour, LastColour) = HasTwoSides ? (-farthest, farthest) : (Lowest, Highest);
    }

    public double Left { get; }

    public double Right { get; }

    public double Bottom { get; }

    public double Top { get; }

    /// <summary>The lowest height that is shown.</summary>
    public double Lowest { get; }

    public double Highest { get; }

    /// <summary>A landscape, or else a map.</summary>
    public bool IsSurface { get; }

    /// <summary>Whether it takes one colour for what is below 0 and another for what is above.</summary>
    public bool HasTwoSides { get; }

    /// <summary>The height with the first of the colours. Below it nothing changes.</summary>
    public double FirstColour { get; }

    public double LastColour { get; }

    /// <summary>How many cells the grid has along x, and as many along y.</summary>
    public int Cells { get; }

    /// <summary>Short lines through places of the same height.</summary>
    public ImmutableArray<(GraphPoint From, GraphPoint To)> Contours { get; private init; } = [];

    protected override bool IsFinite => double.IsFinite(2 * (LastColour - FirstColour));

    internal override bool IsOf(GraphKind kind) => kind == (IsSurface ? GraphKind.Surface : GraphKind.Map);

    /// <summary>The height at a corner of the grid, or NaN where there is none.</summary>
    public double HeightAt(int column, int row) => _heights[column * (Cells + 1) + row];

    internal static FieldPlot? Of(
        Func<double, double, double> function, (double Low, double High) x, (double Low, double High) y,
        bool isSurface, bool hasContours, bool isSmall)
    {
        var cells = isSmall ? SmallCells : isSurface ? SurfaceCells : MapCells;
        var (stepX, stepY) = ((x.High - x.Low) / cells, (y.High - y.Low) / cells);
        var heights = new double[(cells + 1) * (cells + 1)];
        // Parallel.For shares the columns among the processor's cores. They
        // may not touch each other's work, and do not: each has its own part.
        Parallel.For(0, cells + 1, column =>
        {
            for (var row = 0; row <= cells; row++)
            {
                var (atX, atY) = (x.Low + stepX * column, y.Low + stepY * row);
                var height = function(atX, atY);
                heights[column * (cells + 1) + row] = double.IsFinite(height) ? height : Around(atX, atY);
            }
        });

        if (GraphReach.Of(heights, Closer, Beside, cut: 0.03) is not { } reach)
            return null;

        var plot = new FieldPlot(function, heights, cells, x, y, GraphReach.WithHeight(reach.Low, reach.High), isSurface);
        return hasContours && plot.IsFinite ? plot.WithContours() : plot;

        // On both sides, in front and behind, or along the diagonal: sin(x)/x
        // has a value beside x = 0, but none in front of it.
        double Around(double atX, double atY)
        {
            var (besideX, besideY) = (stepX / 1000, stepY / 1000);
            foreach (var (towardsX, towardsY) in new[] { (besideX, 0), (0, besideY), (besideX, besideY) })
            {
                var height = GraphReach.Between(
                    function(atX - towardsX, atY - towardsY), function(atX + towardsX, atY + towardsY));
                if (double.IsFinite(height))
                    return height;
            }

            return double.NaN;
        }

        IEnumerable<double> Closer(int at)
        {
            const int each = 20;
            var (column, row) = Math.DivRem(at, cells + 1);
            return from i in Enumerable.Range(-each, 2 * each + 1)
                   from j in Enumerable.Range(-each, 2 * each + 1)
                   select function(
                       Math.Clamp(x.Low + stepX * (column + (double)i / each), x.Low, x.High),
                       Math.Clamp(y.Low + stepY * (row + (double)j / each), y.Low, y.High));
        }

        int[] Beside(int at)
        {
            var (column, row) = Math.DivRem(at, cells + 1);
            return column > 0 && column < cells && row > 0 && row < cells ? [at - cells - 2, at + cells + 2] : [];
        }
    }

    private FieldPlot WithContours() => new(_function, _heights, Cells, (Left, Right), (Bottom, Top), (Lowest, Highest), IsSurface)
    {
        Contours = [.. ColourMarks(8).SelectMany(mark => ContourAt(mark.At))],
    };

    // Each cell by itself: where the height is passed on two of its sides, a
    // short line goes from one to the other. On four sides there are two.
    private IEnumerable<(GraphPoint, GraphPoint)> ContourAt(double height)
    {
        var each = Math.Max(1, Cells / ContourCells);
        var passed = new List<GraphPoint>(4);
        for (var column = 0; column < Cells; column += each)
        {
            for (var row = 0; row < Cells; row += each)
            {
                passed.Clear();
                Side(column, row, column + each, row);
                Side(column + each, row, column + each, row + each);
                Side(column + each, row + each, column, row + each);
                Side(column, row + each, column, row);
                for (var i = 0; i + 1 < passed.Count; i += 2)
                    yield return (passed[i], passed[i + 1]);
            }
        }

        void Side(int column, int row, int toColumn, int toRow)
        {
            var (from, to) = (HeightAt(column, row) - height, HeightAt(toColumn, toRow) - height);
            // A step as high as the whole map is a gap and no slope.
            if (from < 0 == to < 0 || !(Math.Abs(to - from) <= LastColour - FirstColour))
                return;

            var part = from / (from - to);
            passed.Add(new(XOf(column + (toColumn - column) * part), YOf(row + (toRow - row) * part)));
        }
    }

    private double XOf(double column) => Left + (Right - Left) * column / Cells;

    private double YOf(double row) => Bottom + (Top - Bottom) * row / Cells;

    /// <summary>Round heights from the first colour to the last.</summary>
    public ImmutableArray<GraphMark> ColourMarks(int about) => GraphMarks.Between(FirstColour, LastColour, about);

    /// <summary>Which part of the way from the first colour to the last a height is.</summary>
    public double ColourOf(double height) => Math.Clamp((height - FirstColour) / (LastColour - FirstColour), 0, 1);

    public override string? ReadingAt(double x, double y)
    {
        if (IsSurface)
            return null;

        var (reading, height) = ($"x = {GraphNumber.ToRead(x)}    y = {GraphNumber.ToRead(y)}", _function(x, y));
        return double.IsFinite(height) ? $"{reading}    z = {GraphNumber.ToRead(height)}" : reading;
    }
}
