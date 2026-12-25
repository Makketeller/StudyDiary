// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>A number at the edge of a graph.</summary>
/// <param name="At">Where it stands. On a logarithmic axis that is its power of ten.</param>
public readonly record struct GraphMark(double At, string Text);

/// <summary>Which numbers stand at the edge of a graph.</summary>
internal static class GraphMarks
{
    /// <summary>Round numbers, about as many as asked for.</summary>
    public static ImmutableArray<GraphMark> Between(double from, double to, int about)
    {
        var step = Step(to - from, about);

        // A little of the step, since -0.2 / 0.1 is not quite -2. The count is
        // held down for a graph so far from 0 that a step adds nothing to it.
        var first = Math.Ceiling(from / step - 1e-6);
        var count = (int)Math.Clamp(Math.Floor(to / step + 1e-6) - first + 1, 0, 3 * about);
        return [.. Enumerable.Range(0, count).Select(i => (first + i) * step).Select(at => new GraphMark(at, GraphNumber.ToShow(at, step)))];
    }

    /// <summary>A round step that goes into a length about as often as asked for.</summary>
    public static double Step(double length, int about)
    {
        var rough = length / about;
        var ten = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        return ten * (rough / ten) switch { < 1.5 => 1, < 3.5 => 2, < 7.5 => 5, _ => 10 };
    }

    /// <summary>The same for an axis that goes by powers of ten.</summary>
    /// <param name="from">The power of ten it begins with.</param>
    public static ImmutableArray<GraphMark> BetweenPowers(double from, double to, int about)
    {
        // Too short for powers of ten: round numbers, nearer to each other the higher they are.
        if (to - from < 0.7)
            return [.. Between(Math.Pow(10, from), Math.Pow(10, to), about).Where(mark => mark.At > 0).Select(mark => mark with { At = Math.Log10(mark.At) })];

        var (first, last) = ((int)Math.Ceiling(from - 1e-6), (int)Math.Floor(to + 1e-6));
        // 1, 2 and 5 of each power, while there is room for them.
        if (3 * (to - from) <= about)
            return [.. Enumerable.Range(first - 1, last - first + 3).SelectMany(power => new[] { 1, 2, 5 }.Select(digit => (power, number: digit * Math.Pow(10, power))))
                .Select(mark => new GraphMark(Math.Log10(mark.number), GraphNumber.ToShow(mark.number, Math.Pow(10, mark.power))))
                .Where(mark => mark.At >= from - 1e-6 && mark.At <= to + 1e-6)];

        var step = Math.Max(1, (int)Math.Ceiling((last - first) / (double)about));
        return [.. Enumerable.Range(first, last - first + 1).Where(power => power % step == 0)
            .Select(power => new GraphMark(power, GraphNumber.PowerOfTen(power)))];
    }
}
