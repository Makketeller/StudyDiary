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
/// A direction and a strength for every x and y. All vectors are drawn as long
/// as each other, with their strength as a colour: by its length the weak ones
/// could not be seen beside a strong one.
/// </summary>
public sealed class VectorPlot : GraphPlot
{
    // For the strongest of them, close enough to find it.
    private const int Cells = 100;

    private readonly Func<double, double, double> _x;
    private readonly Func<double, double, double> _y;

    private VectorPlot(
        Func<double, double, double> x, Func<double, double, double> y,
        (double Low, double High) across, (double Low, double High) up, double strongest)
    {
        (_x, _y, Strongest) = (x, y, strongest);
        (Left, Right, Bottom, Top) = (across.Low, across.High, up.Low, up.High);
    }

    public double Left { get; }

    public double Right { get; }

    public double Bottom { get; }

    public double Top { get; }

    /// <summary>The strength with the last of the colours. The first is for none.</summary>
    public double Strongest { get; }

    protected override bool IsFinite => double.IsFinite(2 * Strongest);

    internal override bool IsOf(GraphKind kind) => kind == GraphKind.Vectors;

    internal static VectorPlot? Of(
        Func<double, double, double> x, Func<double, double, double> y, (double Low, double High) across, (double Low, double High) up)
    {
        var plot = new VectorPlot(x, y, across, up, 0);
        var strengths = new double[(Cells + 1) * (Cells + 1)];
        for (var i = 0; i < strengths.Length; i++)
            strengths[i] = plot.StrengthAt(i / (Cells + 1), i % (Cells + 1));

        var reach = GraphReach.Of(
            strengths,
            at => from i in Enumerable.Range(-20, 41)
                  from j in Enumerable.Range(-20, 41)
                  select plot.StrengthAt(at / (Cells + 1) + i / 20.0, at % (Cells + 1) + j / 20.0),
            at => at / (Cells + 1) is > 0 and < Cells && at % (Cells + 1) is > 0 and < Cells ? [at - Cells - 2, at + Cells + 2] : [],
            cut: 0.04);
        return reach is null ? null : new(x, y, across, up, reach.Value.High > 0 ? reach.Value.High : 1);
    }

    private double StrengthAt(double column, double row) =>
        VectorAt(Left + (Right - Left) * column / Cells, Bottom + (Top - Bottom) * row / Cells)?.Strength ?? double.NaN;

    /// <summary>The one at a place, or null where there is none.</summary>
    public GraphVector? VectorAt(double x, double y)
    {
        var vector = new GraphVector(new(x, y), _x(x, y), _y(x, y));
        return double.IsFinite(vector.Strength) ? vector : null;
    }

    /// <summary>One in the middle of every field of a chessboard. Those of no strength have no direction, and are left out.</summary>
    public ImmutableArray<GraphVector> Vectors(int columns, int rows) =>
    [
        .. from column in Enumerable.Range(0, columns)
           from row in Enumerable.Range(0, rows)
           let vector = VectorAt(Left + (Right - Left) * (column + 0.5) / columns, Bottom + (Top - Bottom) * (row + 0.5) / rows)
           where vector?.Strength > Strongest * 1e-6
           select vector.Value,
    ];

    public ImmutableArray<GraphMark> StrengthMarks(int about) => GraphMarks.Between(0, Strongest, about);

    public override string? ReadingAt(double x, double y)
    {
        var reading = $"x = {GraphNumber.ToRead(x)}    y = {GraphNumber.ToRead(y)}";
        return VectorAt(x, y) is { } vector ? $"{reading}    strength = {GraphNumber.ToRead(vector.Strength)}" : reading;
    }
}

/// <param name="At">Where its middle is.</param>
/// <param name="X">How much of it goes across.</param>
/// <param name="Y">How much of it goes up.</param>
public readonly record struct GraphVector(GraphPoint At, double X, double Y)
{
    public double Strength => Math.Sqrt(X * X + Y * Y);
}
