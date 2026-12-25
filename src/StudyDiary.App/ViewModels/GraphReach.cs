// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// From where to where the values of a graph go. A function that goes to
/// infinity has no highest value, and shows its middle part instead.
/// </summary>
internal static class GraphReach
{
    /// <param name="values">Each finite, or NaN where there is none.</param>
    /// <param name="closer">The values close around one of them, looked at more closely, given its place in the list.</param>
    /// <param name="beside">The places next to a place on both sides, or fewer at an edge.</param>
    /// <param name="cut">How much of the values is left out at an end that goes to infinity.</param>
    public static (double Low, double High)? Of(
        double[] values, Func<int, IEnumerable<double>> closer, Func<int, int[]> beside, double cut)
    {
        var (low, high) = (double.PositiveInfinity, double.NegativeInfinity);
        foreach (var value in values)
        {
            // A NaN is neither.
            if (value < low)
                low = value;
            if (value > high)
                high = value;
        }

        if (low > high)
            return null;

        var reach = high - low;
        var (lowGoesOn, highGoesOn) = (GoesOn(low), GoesOn(high));
        if (!lowGoesOn && !highGoesOn)
            return (low, high);

        // Only now, since putting them in order takes longer than all the rest.
        var sorted = values.Where(double.IsFinite).ToArray();
        Array.Sort(sorted);
        if (lowGoesOn)
            low = Math.Min(sorted[(int)(sorted.Length * cut)], high);
        if (highGoesOn)
            high = Math.Max(sorted[(int)(sorted.Length * (1 - cut))], low);
        return (low, high);

        // A closer look at a top finds one about as high. Where the function
        // goes to infinity it finds one many times higher, or stands on the
        // place itself, far above both its neighbours.
        bool GoesOn(double extreme)
        {
            // A top that is nearly 0 is many times higher than nothing, and still no infinity.
            if (Math.Abs(extreme) <= reach / 100)
                return false;

            var at = Array.IndexOf(values, extreme);
            var highest = closer(at).Where(double.IsFinite).Select(value => value * Math.Sign(extreme)).DefaultIfEmpty(0).Max();
            return highest > 5 * Math.Abs(extreme)
                || beside(at) is { Length: 2 } both && both.All(i => Math.Abs(values[i]) < Math.Abs(extreme) / 5);
        }
    }

    /// <summary>The same with some height for values that are all alike.</summary>
    public static (double Low, double High) WithHeight(double low, double high)
    {
        if (high - low > 1e-12 * Math.Max(Math.Abs(high), Math.Abs(low)))
            return (low, high);

        var around = low == 0 ? 1 : Math.Abs(low) / 2;
        return (low - around, high + around);
    }

    /// <summary>
    /// The value at a place that has none, when it is the same on both sides:
    /// sin(x)/x has no value at 0, and people draw the curve through. 1/x has
    /// another on each side, and stays without.
    /// </summary>
    public static double Between(double before, double after) =>
        Math.Abs(before - after) <= 1e-3 * Math.Max(Math.Abs(before), Math.Abs(after)) && double.IsFinite(before + after)
            ? (before + after) / 2
            : double.NaN;
}
