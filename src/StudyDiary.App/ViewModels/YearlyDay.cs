// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>A day that comes every year, such as a birthday.</summary>
public readonly record struct YearlyDay
{
    // A leap year, so that 29 February is a day too.
    private const int LongestYear = 2000;
    private const string Written = "MM-dd";

    public YearlyDay(int month, int day)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(month, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(month, 12);
        ArgumentOutOfRangeException.ThrowIfLessThan(day, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(day, DaysIn(month));

        Month = month;
        Day = day;
    }

    public int Month { get; }

    public int Day { get; }

    public static int DaysIn(int month) => DateTime.DaysInMonth(LongestYear, month);

    /// <summary>The day in that year. 29 February is the 28th where there is none.</summary>
    public DateOnly In(int year) => new(year, Month, Math.Min(Day, DateTime.DaysInMonth(year, Month)));

    /// <summary>Null for what is not a day.</summary>
    public static YearlyDay? Read(string? text) =>
        DateOnly.TryParseExact(
            $"{LongestYear}-{text}", $"yyyy-{Written}", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? new(day.Month, day.Day)
            : null;

    /// <summary>As it is kept: "03-14" for 14 March.</summary>
    public override string ToString() => In(LongestYear).ToString(Written, CultureInfo.InvariantCulture);
}
