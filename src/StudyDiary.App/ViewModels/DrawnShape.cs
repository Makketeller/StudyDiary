// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The look of a drawing as 256 numbers: how much ink runs in each of four
/// directions, in each square of an 8 by 8 grid. Two drawings of one symbol
/// give much the same numbers, however large they are, however fast they were
/// drawn, and whichever stroke came first.
/// </summary>
public sealed class DrawnShape
{
    private const int Grid = 8;
    private const int Directions = 4;

    // Ink near the edge is shared with a square outside, which is then left out.
    private const int Side = Grid + 2;

    // How far apart the points are that a stroke is measured at, where the
    // whole drawing is 1.
    private const double Step = 0.03;

    // What a dot weighs in each direction, since it runs in none.
    private const double DotInk = 0.6;

    // A byte each, and not a float: there are more than thirty thousand
    // example drawings, and all of them are kept in memory.
    private readonly byte[] _numbers;

    private DrawnShape(byte[] numbers) => _numbers = numbers;

    public static DrawnShape Of(IReadOnlyList<IReadOnlyList<InkPoint>> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);

        var ink = new double[Side * Side * Directions];
        foreach (var stroke in ToUnitSquare(strokes))
            AddStroke(ink, stroke);

        return new(ToNumbers(ink));
    }

    /// <summary>1 for the same drawing, 0 for one with ink in none of the same places.</summary>
    public double LikenessTo(DrawnShape other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var sum = 0;
        for (var i = 0; i < _numbers.Length; i++)
            sum += _numbers[i] * other._numbers[i];

        return sum / (double)(byte.MaxValue * byte.MaxValue);
    }

    // The longer side becomes 1, and the drawing is put in the middle.
    private static IEnumerable<InkPoint[]> ToUnitSquare(IReadOnlyList<IReadOnlyList<InkPoint>> strokes)
    {
        var all = strokes.SelectMany(stroke => stroke).ToList();
        if (all.Count == 0)
            return [];

        var (left, right) = (all.Min(point => point.X), all.Max(point => point.X));
        var (top, bottom) = (all.Min(point => point.Y), all.Max(point => point.Y));
        var size = Math.Max(Math.Max(right - left, bottom - top), 1e-6);

        return strokes.Where(stroke => stroke.Count > 0).Select(stroke => stroke
            .Select(point => new InkPoint(
                (point.X - (left + right) / 2) / size + 0.5,
                (point.Y - (top + bottom) / 2) / size + 0.5))
            .ToArray());
    }

    private static void AddStroke(double[] ink, InkPoint[] stroke)
    {
        var points = EvenlySpaced(stroke);
        if (points.Length == 1)
        {
            for (var direction = 0; direction < Directions; direction++)
                AddPoint(ink, points[0], direction, DotInk);
            return;
        }

        for (var i = 0; i < points.Length; i++)
        {
            // From the point before to the point after, so that a shaking hand
            // matters less.
            var from = points[Math.Max(i - 1, 0)];
            var to = points[Math.Min(i + 1, points.Length - 1)];

            // Left to right and right to left are the same line, so half a
            // turn is all there is.
            var angle = Math.Atan2(to.Y - from.Y, to.X - from.X);
            var halfTurns = (angle + 2 * Math.PI) % Math.PI / Math.PI;
            AddPoint(ink, points[i], halfTurns * Directions, 1);
        }
    }

    /// <summary>The stroke in steps of one length, or its middle alone when it is a dot.</summary>
    private static InkPoint[] EvenlySpaced(InkPoint[] stroke)
    {
        var lengths = new double[stroke.Length];
        for (var i = 1; i < stroke.Length; i++)
            lengths[i] = lengths[i - 1] + double.Hypot(stroke[i].X - stroke[i - 1].X, stroke[i].Y - stroke[i - 1].Y);

        var total = lengths[^1];
        if (total < Step)
            return [new(stroke.Average(point => point.X), stroke.Average(point => point.Y))];

        var points = new InkPoint[Math.Max((int)(total / Step) + 1, 3)];
        for (int i = 0, next = 1; i < points.Length; i++)
        {
            var at = total * i / (points.Length - 1);
            while (next < stroke.Length - 1 && lengths[next] < at)
                next++;

            var (a, b) = (stroke[next - 1], stroke[next]);
            var length = lengths[next] - lengths[next - 1];
            var part = length > 0 ? Math.Min(1, (at - lengths[next - 1]) / length) : 0;
            points[i] = new(a.X + part * (b.X - a.X), a.Y + part * (b.Y - a.Y));
        }

        return points;
    }

    // Shared between the nearest squares and directions, so that a line a
    // little to the side gives numbers that are only a little different.
    private static void AddPoint(double[] ink, InkPoint point, double direction, double amount)
    {
        var (x, y) = (point.X * (Grid - 1) + 1, point.Y * (Grid - 1) + 1);
        var (column, row, whole) = ((int)x, (int)y, (int)direction);
        var (right, down, turned) = (x - column, y - row, direction - whole);

        AddToSquare(column, row, (1 - right) * (1 - down));
        AddToSquare(column + 1, row, right * (1 - down));
        AddToSquare(column, row + 1, (1 - right) * down);
        AddToSquare(column + 1, row + 1, right * down);

        void AddToSquare(int atColumn, int atRow, double share)
        {
            var square = (atRow * Side + atColumn) * Directions;
            ink[square + whole % Directions] += amount * share * (1 - turned);
            ink[square + (whole + 1) % Directions] += amount * share * turned;
        }
    }

    // The root keeps one long line from counting for more than all the rest.
    private static byte[] ToNumbers(double[] ink)
    {
        var numbers = new double[Grid * Grid * Directions];
        for (var row = 0; row < Grid; row++)
        {
            for (var i = 0; i < Grid * Directions; i++)
                numbers[row * Grid * Directions + i] = Math.Sqrt(ink[((row + 1) * Side + 1) * Directions + i]);
        }

        var length = Math.Sqrt(numbers.Sum(number => number * number));
        return [.. numbers.Select(number => length > 0 ? (byte)Math.Round(number / length * byte.MaxValue) : (byte)0)];
    }
}
