// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A day Puff dresses for, from three days before it to three days after
/// (DESIGN §10).
/// </summary>
public sealed record Occasion(Outfit Outfit, DateOnly Day)
{
    private const int DaysAround = 3;

    public DateOnly From => Day.AddDays(-DaysAround);

    public DateOnly Until => Day.AddDays(DaysAround);

    /// <summary>
    /// What there is to dress for today, or null. A birthday goes before a
    /// holiday.
    /// </summary>
    public static Occasion? On(DateOnly today, YearlyDay? birthday)
    {
        // The days around New Year are in two years.
        int[] years = [today.Year - 1, today.Year, today.Year + 1];
        var birthdays = birthday is { } day
            ? years.Select(year => new Occasion(Outfit.Birthday, day.In(year)))
            : [];

        return birthdays.Concat(years.SelectMany(HolidaysIn))
            .FirstOrDefault(occasion => occasion.From <= today && today <= occasion.Until);
    }

    private static IEnumerable<Occasion> HolidaysIn(int year) =>
    [
        new(Outfit.Valentine, new(year, 2, 14)),
        new(Outfit.Easter, EasterSunday(year)),
        new(Outfit.Midsummer, MidsummerEve(year)),
        new(Outfit.Halloween, new(year, 10, 31)),
        new(Outfit.Lucia, new(year, 12, 13)),
        new(Outfit.Christmas, new(year, 12, 24)),
        new(Outfit.NewYear, new(year, 12, 31)),
    ];

    // The Friday from 19 to 25 June, as in Sweden.
    private static DateOnly MidsummerEve(int year)
    {
        var first = new DateOnly(year, 6, 19);
        return first.AddDays((DayOfWeek.Friday - first.DayOfWeek + 7) % 7);
    }

    // The Sunday after the first full moon of spring, by the rule of the Gregorian
    // calendar (the "anonymous" algorithm of 1876, as Meeus gives it).
    private static DateOnly EasterSunday(int year)
    {
        var (century, ofCentury) = Math.DivRem(year, 100);
        var golden = year % 19;
        var moon = (19 * golden + century - century / 4 - (century - (century + 8) / 25 + 1) / 3 + 15) % 30;
        var weekday = (32 + 2 * (century % 4) + 2 * (ofCentury / 4) - moon - ofCentury % 4) % 7;
        var late = (golden + 11 * moon + 22 * weekday) / 451;
        var (month, day) = Math.DivRem(moon + weekday - 7 * late + 114, 31);
        return new(year, month, day + 1);
    }
}
