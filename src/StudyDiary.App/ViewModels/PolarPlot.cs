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
/// Curves around a middle: how far out they are at every angle. Less than
/// nothing goes to the other side, as it does on paper.
/// </summary>
public sealed class PolarPlot : GraphPlot
{
    private const int Samples = 20_000;

    private PolarPlot(double radius, ImmutableArray<GraphMark> rings, ImmutableArray<GraphCurve> curves) =>
        (Radius, Rings, Curves) = (radius, rings, curves);

    /// <summary>How far out the outermost ring is.</summary>
    public double Radius { get; }

    /// <summary>From the inside out, the outermost among them.</summary>
    public ImmutableArray<GraphMark> Rings { get; }

    /// <summary>With the middle at 0, 0 and the angle 0 to the right.</summary>
    public ImmutableArray<GraphCurve> Curves { get; }

    protected override bool IsFinite => double.IsFinite(2 * Radius);

    internal override bool IsOf(GraphKind kind) => kind == GraphKind.Polar;

    internal static PolarPlot? Of(Graph graph, IReadOnlyList<Func<double, double, double>> functions, (double Low, double High) angles)
    {
        var (step, beside) = ((angles.High - angles.Low) / Samples, (angles.High - angles.Low) / Samples / 100);
        var distances = functions.Select(function => Enumerable.Range(0, Samples + 1).Select(i => DistanceAt(function, i)).ToArray()).ToList();
        var farthest = functions.Zip(distances).Select(curve => Reach(curve.First, curve.Second)).OfType<double>().DefaultIfEmpty(double.NaN).Max();
        if (double.IsNaN(farthest))
            return null;

        if (farthest == 0)
            farthest = 1;
        var between = GraphMarks.Step(farthest, 4);
        var radius = Math.Ceiling(farthest / between - 1e-9) * between;
        return new(
            radius, GraphMarks.Between(between, radius, 4),
            [.. graph.Formulas.Zip(distances).Select(curve => new GraphCurve(curve.First, LinesOf(curve.Second, radius)))]);

        double DistanceAt(Func<double, double, double> function, int i)
        {
            var angle = angles.Low + step * i;
            var distance = function(angle, 0);
            return double.IsFinite(distance) ? distance : GraphReach.Between(function(angle - beside, 0), function(angle + beside, 0));
        }

        double? Reach(Func<double, double, double> function, double[] distances) => GraphReach.Of(
            [.. distances.Select(Math.Abs)],
            at => Enumerable.Range(-500, 1001).Select(i => Math.Abs(function(angles.Low + step * (at + i / 500.0), 0))),
            at => at is > 0 and < Samples ? [at - 1, at + 1] : [],
            cut: 0.06)?.High;

        ImmutableArray<ImmutableArray<GraphPoint>> LinesOf(double[] distances, double radius)
        {
            var lines = new GraphLines(radius / 1000, radius / 1000);
            for (var i = 0; i <= Samples; i++)
            {
                if (Math.Abs(distances[i]) <= 3 * radius)
                    lines.Add(PointAt(angles.Low + step * i, distances[i]));
                else
                    lines.End();
            }

            return lines.All();
        }
    }

    private static GraphPoint PointAt(double angle, double distance) => new(distance * Math.Cos(angle), distance * Math.Sin(angle));

    public override string? ReadingAt(double x, double y)
    {
        var distance = Math.Sqrt(x * x + y * y);
        if (distance > Radius)
            return null;

        var degrees = (int)Math.Round(Math.Atan2(y, x) * 180 / Math.PI);
        return $"θ = {(degrees < 0 ? degrees + 360 : degrees)}°    r = {GraphNumber.ToRead(distance)}";
    }
}
