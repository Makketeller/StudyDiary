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
/// Curves in a plane with an axis across and one going up: y for every x, or
/// the path of something as time goes. On a logarithmic axis the numbers here
/// are powers of ten, so that whoever draws it need not know.
/// </summary>
public sealed class PlanePlot : GraphPlot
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

    private readonly bool _isLogAcross;
    private readonly bool _isLogUp;
    private readonly Func<double, double>? _onlyCurve;

    private PlanePlot(
        (double Low, double High) across, (double Low, double High) up, ImmutableArray<GraphCurve> curves,
        bool isLogAcross = false, bool isLogUp = false, Func<double, double>? onlyCurve = null)
    {
        (Left, Right, Bottom, Top, Curves) = (across.Low, across.High, up.Low, up.High, curves);
        (_isLogAcross, _isLogUp, _onlyCurve) = (isLogAcross, isLogUp, onlyCurve);
    }

    public double Left { get; }

    public double Right { get; }

    public double Bottom { get; }

    public double Top { get; }

    public ImmutableArray<GraphCurve> Curves { get; }

    /// <summary>Whether a circle has to look like one, as it does for a path.</summary>
    public bool IsRound { get; private init; }

    /// <summary>Small steps along a path, for arrowheads that say which way it goes.</summary>
    public ImmutableArray<(GraphPoint From, GraphPoint To)> Heads { get; private init; } = [];

    /// <summary>Whether there is a line where x is 0.</summary>
    public bool HasZeroAcross => !_isLogAcross && Left <= 0 && Right >= 0;

    public bool HasZeroUp => !_isLogUp && Bottom <= 0 && Top >= 0;

    protected override bool IsFinite => double.IsFinite(Right - Left) && double.IsFinite(Top - Bottom);

    internal override bool IsOf(GraphKind kind) => kind == (IsRound ? GraphKind.Path : GraphKind.Curve);

    // y for every x

    internal static PlanePlot? OfCurves(
        Graph graph, IReadOnlyList<Func<double, double, double>> functions, (double Low, double High) range, out string? problem)
    {
        problem = null;
        if (graph.IsLogAcross && range.Low <= 0)
        {
            problem = "A logarithmic axis has no place for 0. Let x begin a little above it.";
            return null;
        }

        var (left, right) = graph.IsLogAcross ? (Math.Log10(range.Low), Math.Log10(range.High)) : range;
        var curves = new List<(string Formula, double[] Heights, double Low, double High)>();
        foreach (var (formula, function) in graph.Formulas.Zip(functions.Select(function => OnAxes(function, graph))))
        {
            var heights = HeightsOf(function, left, right);
            if (Reach(function, heights, left, right) is not var (low, high))
            {
                problem = graph.IsLogUp && Reach(OnAxes(functions[curves.Count], graph with { IsLogUp = false }), left, right) is not null
                    ? $"{formula} is never above 0, and a logarithmic axis has only that."
                    : $"{formula} has no value for these x.";
                return null;
            }

            curves.Add((formula, heights, low, high));
        }

        var (bottom, top) = GraphReach.WithHeight(curves.Min(curve => curve.Low), curves.Max(curve => curve.High));
        var room = (top - bottom) * Room;
        (bottom, top) = (bottom - room, top + room);
        return new((left, right), (bottom, top),
            [.. curves.Select(curve => new GraphCurve(curve.Formula, LinesOf(curve.Heights, left, right, bottom, top)))],
            graph.IsLogAcross, graph.IsLogUp, functions.Count == 1 ? x => functions[0](x, 0) : null);
    }

    // The function from one axis to the other, whatever these go by.
    private static Func<double, double> OnAxes(Func<double, double, double> function, Graph graph) => (graph.IsLogAcross, graph.IsLogUp) switch
    {
        (false, false) => x => function(x, 0),
        (true, false) => x => function(Math.Pow(10, x), 0),
        (false, true) => x => Math.Log10(function(x, 0)),
        (true, true) => x => Math.Log10(function(Math.Pow(10, x), 0)),
    };

    private static double At(int sample, double left, double right) => left + (right - left) * sample / Samples;

    private static double[] HeightsOf(Func<double, double> function, double left, double right)
    {
        var beside = (right - left) / Samples / 100;
        var heights = new double[Samples + 1];
        for (var i = 0; i <= Samples; i++)
        {
            var x = At(i, left, right);
            var y = function(x);
            heights[i] = double.IsFinite(y) ? y : GraphReach.Between(function(x - beside), function(x + beside));
        }

        return heights;
    }

    private static (double Low, double High)? Reach(Func<double, double> function, double left, double right) =>
        Reach(function, HeightsOf(function, left, right), left, right);

    private static (double Low, double High)? Reach(Func<double, double> function, double[] heights, double left, double right)
    {
        const int closer = 1000;
        return GraphReach.Of(heights, Around, at => at > 0 && at < Samples ? [at - 1, at + 1] : [], cut: 0.06);

        IEnumerable<double> Around(int at)
        {
            var (from, to) = (At(Math.Max(at - 1, 0), left, right), At(Math.Min(at + 1, Samples), left, right));
            return Enumerable.Range(0, closer + 1).Select(i => function(from + (to - from) * i / closer));
        }
    }

    private static ImmutableArray<ImmutableArray<GraphPoint>> LinesOf(
        double[] heights, double left, double right, double bottom, double top)
    {
        var beyond = Beyond * (top - bottom);
        var lines = new GraphLines();
        const int each = Samples / Groups;

        for (var start = 0; start <= Samples; start += each)
        {
            var end = Math.Min(start + each, Samples + 1);
            var group = Enumerable.Range(start, end - start).ToList();
            if (group.All(IsShown))
            {
                foreach (var i in new[] { group[0], group.MinBy(i => heights[i]), group.MaxBy(i => heights[i]), group[^1] }.Distinct().Order())
                    lines.Add(PointAt(i));
                continue;
            }

            foreach (var i in group)
            {
                if (IsShown(i))
                    lines.Add(PointAt(i));
                else
                    lines.End();
            }
        }

        return lines.All();

        bool IsShown(int i) => heights[i] >= bottom - beyond && heights[i] <= top + beyond;

        GraphPoint PointAt(int i) => new(At(i, left, right), heights[i]);
    }

    // Where something is as time goes

    internal static PlanePlot? OfPath(
        Func<double, double, double> x, Func<double, double, double> y, (double Low, double High) time)
    {
        Func<double, double> across = t => x(t, 0), up = t => y(t, 0);
        var (xs, ys) = (HeightsOf(across, time.Low, time.High), HeightsOf(up, time.Low, time.High));
        if (Reach(across, xs, time.Low, time.High) is not { } wide || Reach(up, ys, time.Low, time.High) is not { } high)
            return null;

        var (left, right) = WithRoom(wide);
        var (bottom, top) = WithRoom(high);
        var (beyondX, beyondY) = (Beyond * (right - left), Beyond * (top - bottom));
        var lines = new GraphLines(nearestX: (right - left) / 1500, nearestY: (top - bottom) / 1500);
        for (var i = 0; i <= Samples; i++)
        {
            if (xs[i] >= left - beyondX && xs[i] <= right + beyondX && ys[i] >= bottom - beyondY && ys[i] <= top + beyondY)
                lines.Add(new(xs[i], ys[i]));
            else
                lines.End();
        }

        return new((left, right), (bottom, top), [new GraphCurve("", lines.All())])
        {
            IsRound = true,
            Heads = [.. new[] { 0.12, 0.45, 0.8 }.Select(HeadAt).OfType<(GraphPoint, GraphPoint)>()],
        };

        // Far enough apart to have a direction: a path may stand still for a while.
        (GraphPoint, GraphPoint)? HeadAt(double part)
        {
            var start = (int)(part * Samples);
            for (var i = start; i <= Samples; i++)
            {
                if (Math.Abs(xs[i] - xs[start]) > (right - left) / 100 || Math.Abs(ys[i] - ys[start]) > (top - bottom) / 100)
                    return (new(xs[start], ys[start]), new(xs[i], ys[i]));
            }

            return null;
        }

        static (double, double) WithRoom((double Low, double High) reach)
        {
            var (low, high) = GraphReach.WithHeight(reach.Low, reach.High);
            var room = (high - low) * Room;
            return (low - room, high + room);
        }
    }

    // What stands around it

    /// <summary>Round numbers along x, about as many as asked for.</summary>
    public ImmutableArray<GraphMark> MarksAcross(int about) => MarksAcross(Left, Right, about);

    /// <summary>The same for a part of x, or for more than the curves need.</summary>
    public ImmutableArray<GraphMark> MarksAcross(double left, double right, int about) =>
        _isLogAcross ? GraphMarks.BetweenPowers(left, right, about) : GraphMarks.Between(left, right, about);

    /// <summary>The same along y.</summary>
    public ImmutableArray<GraphMark> MarksUp(int about) => MarksUp(Bottom, Top, about);

    public ImmutableArray<GraphMark> MarksUp(double bottom, double top, int about) =>
        _isLogUp ? GraphMarks.BetweenPowers(bottom, top, about) : GraphMarks.Between(bottom, top, about);

    // With more than one curve there is no saying which is meant.
    public override string? ReadingAt(double x, double y)
    {
        if (IsRound)
            return $"x = {GraphNumber.ToRead(x)}    y = {GraphNumber.ToRead(y)}";

        var across = _isLogAcross ? Math.Pow(10, x) : x;
        var reading = $"x = {GraphNumber.ToRead(across)}";
        return _onlyCurve?.Invoke(across) is { } height && double.IsFinite(height) ? $"{reading}    y = {GraphNumber.ToRead(height)}" : reading;
    }
}
