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
/// What a graph shows, worked out but not yet drawn: which part of the plane,
/// the lines of its curves in the graph's own numbers, and the numbers at its
/// edges. How large it is on a screen is for the view to say.
/// </summary>
public sealed class GraphPlot
{
    // Many more than a screen has dots, or a fast wave would come out as a
    // slow one that is not there.
    private const int Samples = 20_000;

    // Fewer than that are drawn: of each group the first, the lowest, the
    // highest and the last, which look the same.
    private const int Groups = 800;

    // How far above and below what is shown a line still goes. One that comes
    // from beyond has been to infinity, and begins anew.
    private const double Beyond = 2;

    // Room over and under the curves, as a part of their height.
    private const double Room = 0.07;

    private GraphPlot(double left, double right, double bottom, double top, ImmutableArray<GraphCurve> curves)
    {
        (Left, Right, Bottom, Top, Curves) = (left, right, bottom, top, curves);
    }

    public double Left { get; }

    public double Right { get; }

    public double Bottom { get; }

    public double Top { get; }

    public ImmutableArray<GraphCurve> Curves { get; }

    /// <summary>What to draw, or null and why there is nothing to.</summary>
    public static GraphPlot? Of(Graph graph, out string? problem)
    {
        ArgumentNullException.ThrowIfNull(graph);

        problem = null;
        if (GraphFormula.ReadNumber(graph.From) is not { } left || GraphFormula.ReadNumber(graph.To) is not { } right)
            problem = "Where x begins and ends has to be a number.";
        else if (left >= right || !double.IsFinite(right - left))
            problem = "x has to end at a larger number than it begins with.";
        else
            return Of(graph.Formulas, left, right, out problem);

        return null;
    }

    private static GraphPlot? Of(ImmutableArray<string> formulas, double left, double right, out string? problem)
    {
        problem = null;
        var curves = new List<(string Formula, double[] Heights, double Low, double High)>();
        foreach (var formula in formulas)
        {
            var reading = GraphFormula.Read(formula);
            if (reading.Function is not { } function)
            {
                problem = reading.Problem;
                return null;
            }

            var heights = HeightsOf(function, left, right);
            if (Reach(function, heights, left, right) is not var (low, high))
            {
                problem = $"{formula} has no value for these x.";
                return null;
            }

            curves.Add((formula, heights, low, high));
        }

        if (curves.Count == 0)
        {
            problem = "It has no formula.";
            return null;
        }

        var (bottom, top) = (curves.Min(curve => curve.Low), curves.Max(curve => curve.High));
        // A flat line has no height of its own.
        if (top - bottom <= 1e-12 * Math.Max(Math.Abs(top), Math.Abs(bottom)))
        {
            var around = bottom == 0 ? 1 : Math.Abs(bottom) / 2;
            (bottom, top) = (bottom - around, top + around);
        }

        var room = (top - bottom) * Room;
        (bottom, top) = (bottom - room, top + room);
        if (!double.IsFinite(top - bottom))
        {
            problem = "Its values are too large to draw.";
            return null;
        }

        return new(left, right, bottom, top,
            [.. curves.Select(curve => new GraphCurve(curve.Formula, LinesOf(curve.Heights, left, right, bottom, top)))]);
    }

    private static double At(int sample, double left, double right) => left + (right - left) * sample / Samples;

    private static double[] HeightsOf(Func<double, double> function, double left, double right)
    {
        var beside = (right - left) / Samples / 100;
        var heights = new double[Samples + 1];
        for (var i = 0; i <= Samples; i++)
        {
            var x = At(i, left, right);
            var y = function(x);
            if (!double.IsFinite(y))
            {
                // sin(x)/x has no value at 0, but the same one on both sides.
                // 1/x has not.
                var (before, after) = (function(x - beside), function(x + beside));
                y = Math.Abs(before - after) <= 1e-3 * Math.Max(Math.Abs(before), Math.Abs(after)) ? (before + after) / 2 : double.NaN;
            }

            heights[i] = double.IsFinite(y) ? y : double.NaN;
        }

        return heights;
    }

    // From the lowest to the highest value. A curve that goes to infinity has
    // none, and shows its middle part instead.
    private static (double Low, double High)? Reach(Func<double, double> function, double[] heights, double left, double right)
    {
        var sorted = heights.Where(double.IsFinite).ToArray();
        if (sorted.Length == 0)
            return null;

        Array.Sort(sorted);
        var (low, high) = (sorted[0], sorted[^1]);
        if (GoesOn(low))
            low = Math.Min(sorted[(int)(sorted.Length * 0.06)], high);
        if (GoesOn(high))
            high = Math.Max(sorted[(int)(sorted.Length * 0.94)], low);
        return (low, high);

        // A closer look at a top finds one about as high. Where the curve goes
        // to infinity it finds one many times higher, or stands on the place
        // itself, far above both its neighbours.
        bool GoesOn(double extreme)
        {
            const int closer = 1000;
            var at = Array.IndexOf(heights, extreme);
            var (from, to) = (At(Math.Max(at - 1, 0), left, right), At(Math.Min(at + 1, Samples), left, right));
            var highest = Enumerable.Range(0, closer + 1).Select(i => function(from + (to - from) * i / closer))
                .Where(double.IsFinite).Select(y => y * Math.Sign(extreme)).DefaultIfEmpty(0).Max();
            return highest > 5 * Math.Abs(extreme)
                || at > 0 && at < Samples && IsFarBelow(heights[at - 1]) && IsFarBelow(heights[at + 1]);

            bool IsFarBelow(double y) => Math.Abs(y) < Math.Abs(extreme) / 5;
        }
    }

    private static ImmutableArray<ImmutableArray<GraphPoint>> LinesOf(
        double[] heights, double left, double right, double bottom, double top)
    {
        var beyond = Beyond * (top - bottom);
        var lines = ImmutableArray.CreateBuilder<ImmutableArray<GraphPoint>>();
        var line = ImmutableArray.CreateBuilder<GraphPoint>();
        const int each = Samples / Groups;

        for (var start = 0; start <= Samples; start += each)
        {
            var end = Math.Min(start + each, Samples + 1);
            var group = Enumerable.Range(start, end - start).ToList();
            if (group.All(IsShown))
            {
                foreach (var i in new[] { group[0], group.MinBy(i => heights[i]), group.MaxBy(i => heights[i]), group[^1] }.Distinct().Order())
                    line.Add(PointAt(i));
                continue;
            }

            foreach (var i in group)
            {
                if (IsShown(i))
                    line.Add(PointAt(i));
                else
                    EndLine();
            }
        }

        EndLine();
        return lines.ToImmutable();

        bool IsShown(int i) => heights[i] >= bottom - beyond && heights[i] <= top + beyond;

        GraphPoint PointAt(int i) => new(At(i, left, right), heights[i]);

        void EndLine()
        {
            if (line.Count > 1)
                lines.Add(line.ToImmutable());
            line.Clear();
        }
    }

    // The numbers at the edges

    /// <summary>Round numbers along x, about as many as asked for.</summary>
    public ImmutableArray<GraphMark> MarksAcross(int about) => Marks(Left, Right, about);

    /// <summary>The same along y.</summary>
    public ImmutableArray<GraphMark> MarksUp(int about) => Marks(Bottom, Top, about);

    private static ImmutableArray<GraphMark> Marks(double from, double to, int about)
    {
        var rough = (to - from) / about;
        var ten = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var step = ten * (rough / ten) switch { < 1.5 => 1, < 3.5 => 2, < 7.5 => 5, _ => 10 };

        // A little of the step, since -0.2 / 0.1 is not quite -2. The count is
        // held down for a graph so far from 0 that a step adds nothing to it.
        var first = Math.Ceiling(from / step - 1e-6);
        var count = (int)Math.Clamp(Math.Floor(to / step + 1e-6) - first + 1, 0, 3 * about);
        return [.. Enumerable.Range(0, count).Select(i => (first + i) * step).Select(at => new GraphMark(at, GraphNumber.ToShow(at, step)))];
    }
}

/// <summary>One curve, in as many lines as it has pieces.</summary>
public sealed record GraphCurve(string Formula, ImmutableArray<ImmutableArray<GraphPoint>> Lines);

public readonly record struct GraphPoint(double X, double Y);

/// <summary>A number at the edge of a graph.</summary>
public readonly record struct GraphMark(double At, string Text);
