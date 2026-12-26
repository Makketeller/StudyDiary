// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;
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

    /// <summary>The same where nothing stands before it: "Today at 14:30".</summary>
    public static string WhenAlone(DateTime takenAt, TimeProvider clock)
    {
        var when = When(takenAt, clock);
        return char.ToUpperInvariant(when[0]) + when[1..];
    }

    /// <summary>Such as "Tuesday 22 December 2026".</summary>
    public static string Day(DateOnly day) =>
        day.ToString("dddd d MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>Such as "22 December 2026", for a day in the middle of a sentence.</summary>
    public static string ShortDay(DateOnly day) =>
        day.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// Such as "22 December", beside another day whose year is known, and with
    /// its own year when that is another.
    /// </summary>
    public static string DayBeside(DateOnly day, DateOnly other) =>
        day.Year == other.Year ? day.ToString("d MMMM", CultureInfo.InvariantCulture) : ShortDay(day);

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
    /// How long ago a day was, such as "A year ago today", "A year ago this
    /// week" within three days of it, or "Nine months ago".
    /// </summary>
    public static string Ago(DateOnly day, DateOnly today)
    {
        var days = today.DayNumber - day.DayNumber;
        if (days == 1)
            return "Yesterday";
        if (days < 7)
            return $"{Counted(days, "day")} ago";

        // The number of years it is nearest to, which can be just ahead.
        var years = (int)Math.Round(days / 365.25);
        if (years > 0 && Math.Abs(today.AddYears(-years).DayNumber - day.DayNumber) <= OldDays.DaysAround)
            return $"{Counted(years, "year")} ago {(today.AddYears(-years) == day ? "today" : "this week")}";

        var months = WholeMonths(day, today);
        if (months >= 12)
            return $"{Counted(months / 12, "year")} ago";
        if (months > 0)
            return $"{Counted(months, "month")} ago{(today.AddMonths(-months) == day ? " today" : "")}";

        return $"{Counted(days / 7, "week")} ago{(days == 7 ? " today" : "")}";
    }

    /// <summary>
    /// The way from one day to another, such as "The next day" or "Two weeks
    /// earlier".
    /// </summary>
    public static string Step(DateOnly from, DateOnly to)
    {
        var days = Math.Abs(to.DayNumber - from.DayNumber);
        var isLater = to > from;
        if (days == 1)
            return isLater ? "The next day" : "The day before";

        var months = isLater ? WholeMonths(from, to) : WholeMonths(to, from);
        var howFar = months >= 12 ? Counted(months / 12, "year")
            : months > 0 ? Counted(months, "month")
            : days >= 14 ? Counted(days / 7, "week")
            : Counted(days, "day");
        return $"{howFar} {(isLater ? "later" : "earlier")}";
    }

    private static int WholeMonths(DateOnly from, DateOnly to)
    {
        var months = (to.Year - from.Year) * 12 + to.Month - from.Month;
        return from.AddMonths(months) > to ? months - 1 : months;
    }

    private static readonly ImmutableArray<string> SmallNumbers =
        ["Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven", "Twelve", "Thirteen"];

    // At the start of a line: "A week", "Two weeks", "14 years".
    private static string Counted(int count, string unit) =>
        count == 1 ? $"A {unit}"
        : count - 2 < SmallNumbers.Length ? $"{SmallNumbers[count - 2]} {unit}s"
        : $"{count} {unit}s";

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
