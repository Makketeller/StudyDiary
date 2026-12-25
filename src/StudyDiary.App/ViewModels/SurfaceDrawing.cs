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
/// Draws a surface dot by dot. Each dot remembers how near it is, and gets a
/// new colour only from something nearer, so nothing has to be sorted. That is
/// how a graphics card does it, and a processor is fast enough for one surface.
/// </summary>
/// <remarks>An object and not a function, to use its memory again for the next picture.</remarks>
public sealed class SurfaceDrawing
{
    // A line on the surface at every so many cells.
    private const int LineEach = 10;

    // Heights far outside are drawn up to here, and cut off at the box dot by dot.
    private const double Outside = 4 * SurfaceEye.Ceiling;

    private uint[] _dots = [];
    private float[] _near = [];
    private Corner[] _corners = [];

    private readonly record struct Corner(double X, double Y, double Near, double Z, double Light, bool IsThere);

    /// <param name="dots">What to draw into, line by line. Colours as <see cref="GraphColours"/> has them, or 0 where nothing is.</param>
    /// <param name="lineWidth">Of the lines on the surface, in dots.</param>
    public void Draw(
        Span<uint> dots, int width, int height, FieldPlot plot, SurfaceEye eye, ImmutableArray<uint> colours, double lineWidth)
    {
        ArgumentNullException.ThrowIfNull(plot);

        if (_near.Length != width * height)
            (_dots, _near) = (new uint[width * height], new float[width * height]);
        SeeCorners(plot, eye);

        // Each core of the processor draws a strip of the picture, and so none
        // of them ever writes where another does.
        var strips = Math.Clamp(Environment.ProcessorCount, 1, 8);
        Parallel.For(0, strips, strip => DrawStrip(
            height * strip / strips, height * (strip + 1) / strips, width, plot, colours, lineWidth));
        _dots.CopyTo(dots);
    }

    private void DrawStrip(int first, int end, int width, FieldPlot plot, ImmutableArray<uint> colours, double lineWidth)
    {
        Array.Clear(_dots, first * width, (end - first) * width);
        Array.Fill(_near, float.NegativeInfinity, first * width, (end - first) * width);

        var cells = plot.Cells;
        // How a height in the box says its colour.
        var painting = new Painting(
            _dots, _near, width, first, end, colours, lineWidth,
            (plot.Highest - plot.Lowest) / (2 * SurfaceEye.Ceiling * (plot.LastColour - plot.FirstColour)),
            ((plot.Highest + plot.Lowest) / 2 - plot.FirstColour) / (plot.LastColour - plot.FirstColour));

        for (var column = 0; column < cells; column++)
        {
            for (var row = 0; row < cells; row++)
            {
                ref readonly var a = ref _corners[column * (cells + 1) + row];
                ref readonly var b = ref _corners[(column + 1) * (cells + 1) + row];
                ref readonly var c = ref _corners[(column + 1) * (cells + 1) + row + 1];
                ref readonly var d = ref _corners[column * (cells + 1) + row + 1];
                if (!a.IsThere || !c.IsThere)
                    continue;

                var lines = new Lines(
                    column % LineEach == 0, column % LineEach == LineEach - 1, row % LineEach == 0, row % LineEach == LineEach - 1);
                if (b.IsThere)
                    painting.Triangle(a, b, c, lines, isFirst: true);
                if (d.IsThere)
                    painting.Triangle(a, c, d, lines, isFirst: false);
            }
        }
    }

    private void SeeCorners(FieldPlot plot, SurfaceEye eye)
    {
        var cells = plot.Cells;
        if (_corners.Length != (cells + 1) * (cells + 1))
            _corners = new Corner[(cells + 1) * (cells + 1)];

        for (var column = 0; column <= cells; column++)
        {
            for (var row = 0; row <= cells; row++)
            {
                var z = InBox(column, row);
                var (x, y) = (2.0 * column / cells - 1, 2.0 * row / cells - 1);
                var (atX, atY, near) = eye.See(x, y, z);
                // Light from the left and the front. What slopes away from it is darker.
                var slopeX = Slope(InBox(Math.Max(column - 1, 0), row), InBox(Math.Min(column + 1, cells), row));
                var slopeY = Slope(InBox(column, Math.Max(row - 1, 0)), InBox(column, Math.Min(row + 1, cells)));
                var light = 0.8 + 0.3 * (1 - 0.45 * slopeX + 0.35 * slopeY) / Math.Sqrt(1 + slopeX * slopeX + slopeY * slopeY);
                _corners[column * (cells + 1) + row] =
                    new(atX, atY, near, z, double.IsNaN(light) ? 1 : Math.Clamp(light, 0.7, 1.02), !double.IsNaN(z));
            }
        }

        double InBox(int column, int row) => Math.Clamp(
            ((plot.HeightAt(column, row) - plot.Lowest) / (plot.Highest - plot.Lowest) * 2 - 1) * SurfaceEye.Ceiling, -Outside, Outside);

        double Slope(double before, double after) => (after - before) * cells / 4;
    }

    /// <summary>On which sides of a cell a line runs.</summary>
    private readonly record struct Lines(bool Left, bool Right, bool Front, bool Back);

    /// <summary>What stays the same for all triangles of a strip.</summary>
    private readonly struct Painting(
        uint[] dots, float[] near, int width, int first, int end, ImmutableArray<uint> colours, double lineWidth, double scale, double middle)
    {
        /// <param name="isFirst">Whether it is the half of a cell with its front and its right side, or the one with its back and its left.</param>
        public void Triangle(in Corner a, in Corner b, in Corner c, Lines lines, bool isFirst)
        {
            var area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            if (Math.Abs(area) < 1e-9
                || Math.Min(a.Z, Math.Min(b.Z, c.Z)) > SurfaceEye.Ceiling || Math.Max(a.Z, Math.Max(b.Z, c.Z)) < SurfaceEye.Floor)
                return;

            var left = Math.Max(0, (int)Math.Ceiling(Math.Min(a.X, Math.Min(b.X, c.X)) - 0.5));
            var right = Math.Min(width - 1, (int)Math.Floor(Math.Max(a.X, Math.Max(b.X, c.X)) - 0.5));
            var top = Math.Max(first, (int)Math.Ceiling(Math.Min(a.Y, Math.Min(b.Y, c.Y)) - 0.5));
            var bottom = Math.Min(end - 1, (int)Math.Floor(Math.Max(a.Y, Math.Max(b.Y, c.Y)) - 0.5));

            if (top > bottom)
                return;

            // Every dot is a + s (b - a) + t (c - a). These say how s and t
            // change from one dot to the next.
            var (sx, sy) = ((c.Y - a.Y) / area, -(c.X - a.X) / area);
            var (tx, ty) = (-(b.Y - a.Y) / area, (b.X - a.X) / area);
            // How far across and back it is in its cell, and how many dots
            // that is, for the lines.
            var (acrossX, acrossY, backX, backY) = isFirst ? (sx + tx, sy + ty, tx, ty) : (sx, sy, sx + tx, sy + ty);
            var hasLines = lines != default;
            var (across, back) = (1 / Math.Sqrt(acrossX * acrossX + acrossY * acrossY), 1 / Math.Sqrt(backX * backX + backY * backY));

            for (var y = top; y <= bottom; y++)
            {
                for (var x = left; x <= right; x++)
                {
                    var (dx, dy) = (x + 0.5 - a.X, y + 0.5 - a.Y);
                    var (s, t) = (sx * dx + sy * dy, tx * dx + ty * dy);
                    if (s < -1e-9 || t < -1e-9 || s + t > 1 + 1e-9)
                        continue;

                    var z = a.Z + s * (b.Z - a.Z) + t * (c.Z - a.Z);
                    var depth = (float)(a.Near + s * (b.Near - a.Near) + t * (c.Near - a.Near));
                    var at = y * width + x;
                    if (Math.Abs(z) > SurfaceEye.Ceiling + 1e-9 || depth <= near[at])
                        continue;

                    var light = a.Light + s * (b.Light - a.Light) + t * (c.Light - a.Light);
                    if (hasLines)
                    {
                        var (partAcross, partBack) = isFirst ? (s + t, t) : (s, s + t);
                        var distance = Math.Min(
                            Math.Min(lines.Left ? partAcross * across : 9, lines.Right ? (1 - partAcross) * across : 9),
                            Math.Min(lines.Front ? partBack * back : 9, lines.Back ? (1 - partBack) * back : 9));
                        light *= 1 - 0.32 * Math.Clamp(lineWidth / 2 - distance + 0.5, 0, 1);
                    }

                    near[at] = depth;
                    dots[at] = Lit(GraphColours.At(colours, z * scale + middle), light);
                }
            }
        }

        private static uint Lit(uint colour, double light)
        {
            return 0xFF000000 | Channel(16) | Channel(8) | Channel(0);

            uint Channel(int shift) => (uint)Math.Min(255, (colour >> shift & 0xFF) * light) << shift;
        }
    }
}
