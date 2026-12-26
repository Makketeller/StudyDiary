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
/// Chooses the old day "Look back" shows (DESIGN §5). It must not matter on
/// which day someone happens to look, so it goes by the days around a date and
/// not by the date alone, and a day that was shown lately waits its turn.
/// </summary>
internal sealed class OldDays
{
    /// <summary>What is younger than this is not old enough to look back at.</summary>
    internal const int YoungestInDays = 7;

    /// <summary>How many days from the date itself still count as around it.</summary>
    internal const int DaysAround = 3;

    private static readonly ImmutableArray<int> MonthsAgo = [6, 3, 1];

    private readonly IReadOnlyDictionary<DateOnly, int> _written;
    private readonly IReadOnlyDictionary<DateOnly, DateOnly> _shown;
    private readonly DateOnly _today;

    /// <param name="written">
    /// The days something was written on, with how many things.
    /// </param>
    /// <param name="shown">The days shown before, with when they last were.</param>
    public OldDays(
        IReadOnlyDictionary<DateOnly, int> written,
        IReadOnlyDictionary<DateOnly, DateOnly> shown,
        DateOnly today)
    {
        _written = written;
        _shown = shown;
        _today = today;
    }

    /// <summary>
    /// When a day that was shown may come up as if it were new. By then it is
    /// from another time of the year.
    /// </summary>
    public static bool IsForgotten(DateOnly shownOn, DateOnly today) => shownOn <= today.AddMonths(-6);

    /// <summary>
    /// The day to open on, or null when nothing is old enough: the fullest new
    /// one from around this date a year ago, or else in the years before, some
    /// months ago or last week, or else any.
    /// </summary>
    public DateOnly? ToOpenOn(Random random)
    {
        var old = OldEnough().ToList();
        foreach (var date in DatesToRemember(old))
        {
            var around = old
                .Where(day => IsNew(day) && Math.Abs(day.DayNumber - date.DayNumber) <= DaysAround)
                .OrderByDescending(day => _written[day])
                .ThenBy(day => Math.Abs(day.DayNumber - date.DayNumber))
                .ThenByDescending(day => day)
                .ToList();
            if (around.Count > 0)
                return around[0];
        }

        return AnyBut(null, random);
    }

    /// <summary>
    /// Any old day but this one, a new one if there is one, and otherwise the
    /// one not shown for longest. Null when there is no other.
    /// </summary>
    public DateOnly? AnyBut(DateOnly? current, Random random)
    {
        var others = OldEnough().Where(day => day != current).ToList();
        if (others.Count == 0)
            return null;

        var unseen = others.Where(IsNew).ToList();
        return unseen.Count > 0
            ? unseen[random.Next(unseen.Count)]
            : others.OrderBy(day => _shown[day]).ThenBy(day => day).First();
    }

    public bool HasOtherThan(DateOnly? current) => OldEnough().Any(day => day != current);

    /// <summary>The nearest day before this one with something on it, or null.</summary>
    public DateOnly? Before(DateOnly day) => _written.Keys
        .Where(other => other < day)
        .Select(other => (DateOnly?)other)
        .Max();

    /// <summary>
    /// The nearest day after this one with something on it, or null. Today is
    /// not over, so it is not looked back at.
    /// </summary>
    public DateOnly? After(DateOnly day) => _written.Keys
        .Where(other => other > day && other < _today)
        .Select(other => (DateOnly?)other)
        .Min();

    /// <summary>
    /// The days with something on them from so many before this one to as many
    /// after it, each with its place among them all. Not today, as in <see cref="After"/>.
    /// </summary>
    public IReadOnlyList<(DateOnly Day, int Place)> Around(DateOnly day, int count)
    {
        var days = _written.Keys.Where(other => other < _today).Order().ToList();
        var here = days.IndexOf(day);
        if (here < 0)
            return [];

        var first = Math.Max(0, here - count);
        return [.. days.Skip(first).Take(here + count + 1 - first).Select((other, i) => (other, first + i))];
    }

    private IEnumerable<DateOnly> OldEnough() =>
        _written.Keys.Where(day => day <= _today.AddDays(-YoungestInDays)).Order();

    private bool IsNew(DateOnly day) =>
        !_shown.TryGetValue(day, out var shownOn) || IsForgotten(shownOn, _today);

    private IEnumerable<DateOnly> DatesToRemember(List<DateOnly> old)
    {
        if (old.Count == 0)
            yield break;

        for (var years = 1; _today.Year - years >= old[0].Year; years++)
            yield return _today.AddYears(-years);

        foreach (var months in MonthsAgo)
            yield return _today.AddMonths(-months);

        yield return _today.AddDays(-7);
    }
}
