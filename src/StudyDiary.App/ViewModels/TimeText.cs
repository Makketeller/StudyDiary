// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.ViewModels;

/// <summary>Days and times in words, the same on every screen.</summary>
internal static class TimeText
{
    /// <summary>Such as "today at 14:30", or the date once it is older.</summary>
    public static string When(DateTime takenAt, TimeProvider clock)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var day = DateOnly.FromDateTime(takenAt);
        var time = takenAt.ToString("HH:mm", CultureInfo.InvariantCulture);

        if (day == today)
            return $"today at {time}";
        if (day == today.AddDays(-1))
            return $"yesterday at {time}";

        return $"{day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} at {time}";
    }

    /// <summary>Such as "Tuesday 22 December 2026".</summary>
    public static string Day(DateOnly day) =>
        day.ToString("dddd d MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>Such as "22 December 2026", for a day in the middle of a sentence.</summary>
    public static string ShortDay(DateOnly day) =>
        day.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>Such as "December 2026", over the days of one month.</summary>
    public static string Month(DateOnly day) =>
        day.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>Such as "Tuesday 22", for a day under its month.</summary>
    public static string DayOfMonth(DateOnly day) =>
        day.ToString("dddd d", CultureInfo.InvariantCulture);

    /// <summary>Such as "17:15", by the clock on the wall where it was.</summary>
    public static string TimeOfDay(DateTimeOffset moment) =>
        moment.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>
    /// The same as <see cref="Day"/>, over a group of entries: "Today", and no
    /// year in this one.
    /// </summary>
    public static string DayHeading(DateOnly day, DateOnly today) =>
        day == today ? "Today"
        : day.Year == today.Year ? day.ToString("dddd d MMMM", CultureInfo.InvariantCulture)
        : Day(day);

    /// <summary>
    /// When something put away for this long returns, such as "in a week".
    /// </summary>
    public static string Return(ReviewInterval interval) => interval switch
    {
        { Unit: IntervalUnit.Day, Count: 1 } => "tomorrow",
        { Unit: IntervalUnit.Day, Count: var days } when days % 7 == 0 => In(days / 7, "week"),
        { Unit: IntervalUnit.Day, Count: var days } => In(days, "day"),
        { Unit: IntervalUnit.Month, Count: var months } => In(months, "month"),
        { Unit: IntervalUnit.Year, Count: var years } => In(years, "year"),
        _ => throw new ArgumentOutOfRangeException(
            nameof(interval), interval, "Unknown interval unit."),
    };

    private static string In(int count, string unit) =>
        count == 1 ? $"in a {unit}" : $"in {count} {unit}s";
}
