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
/// What a graph shows, worked out but not yet drawn: what is where in the
/// graph's own numbers. How large it is on a screen is for the view to say.
/// </summary>
public abstract class GraphPlot
{
    /// <summary>What to draw, or null and why there is nothing to.</summary>
    /// <param name="isSmall">For a picture as small as a button, which needs less.</param>
    public static GraphPlot? Of(Graph graph, out string? problem, bool isSmall = false)
    {
        ArgumentNullException.ThrowIfNull(graph);

        if (graph.Kind == GraphKind.Unknown)
        {
            problem = "This kind of graph needs a newer version of the app.";
            return null;
        }

        var kind = GraphKindFacts.Of(graph.Kind);
        var second = (Low: 0.0, High: 0.0);
        if (RangeOf(graph.From, graph.To, kind.First, out problem) is not { } first
            || kind.HasSecond && !Found(RangeOf(graph.FromY, graph.ToY, "y", out problem), out second))
            return null;

        if (graph.Formulas.Length == 0)
            problem = "It has no formula.";
        else if (kind.IsPair && graph.Formulas.Length != 2)
            problem = "It needs two formulas.";
        if (problem is not null || ValuesOf(graph, out problem) is not { } values)
            return null;

        var functions = new List<Func<double, double, double>>();
        foreach (var formula in graph.Formulas)
        {
            var reading = GraphFormula.Read(formula, kind.Variables, values);
            if (reading.OfTwo is not { } function)
            {
                problem = reading.Problem;
                return null;
            }

            functions.Add(function);
        }

        var plot = graph.Kind switch
        {
            GraphKind.Curve => PlanePlot.OfCurves(graph, functions, first, out problem),
            GraphKind.Path => PlanePlot.OfPath(functions[0], functions[1], first),
            GraphKind.Polar => PolarPlot.Of(graph, functions, first),
            GraphKind.Vectors => VectorPlot.Of(functions[0], functions[1], first, second),
            _ => (GraphPlot?)FieldPlot.Of(
                functions[0], first, second, graph.Kind == GraphKind.Surface, graph.Kind == GraphKind.Map && graph.HasContours, isSmall),
        };
        if (plot is null)
            problem ??= $"{string.Join(" and ", graph.Formulas)} has no value for these {kind.Variables.Name}.";
        else if (!plot.IsFinite)
            problem = "Its values are too large to draw.";
        return problem is null ? plot : null;

        static bool Found((double, double)? range, out (double, double) found)
        {
            found = range ?? default;
            return range is not null;
        }
    }

    private static (double Low, double High)? RangeOf(string from, string to, string variable, out string? problem)
    {
        problem = null;
        if (GraphFormula.ReadNumber(from) is not { } low || GraphFormula.ReadNumber(to) is not { } high)
            problem = $"Where {variable} begins and ends has to be a number.";
        else if (low >= high || !double.IsFinite(high - low))
            problem = $"{variable} has to end at a larger number than it begins with.";
        else
            return (low, high);

        return null;
    }

    // What the letters stand for.
    private static Dictionary<char, double>? ValuesOf(Graph graph, out string? problem)
    {
        problem = null;
        var values = new Dictionary<char, double>();
        foreach (var letter in graph.Letters)
        {
            if (GraphFormula.ReadNumber(letter.Value) is not { } value)
            {
                problem = $"“{letter.Name}” has to be a number.";
                return null;
            }

            values[letter.Name] = value;
        }

        return values;
    }

    /// <summary>False when its values are too large for a computer to count with.</summary>
    protected abstract bool IsFinite { get; }

    /// <summary>Whether it is what this kind of graph looks like.</summary>
    internal abstract bool IsOf(GraphKind kind);

    /// <summary>What is at a place somebody points at, in words, or null.</summary>
    /// <param name="x">Across, in the numbers of the graph.</param>
    /// <param name="y">Upwards.</param>
    public virtual string? ReadingAt(double x, double y) => null;
}

/// <summary>One curve, in as many lines as it has pieces.</summary>
public sealed record GraphCurve(string Formula, ImmutableArray<ImmutableArray<GraphPoint>> Lines);

public readonly record struct GraphPoint(double X, double Y);
