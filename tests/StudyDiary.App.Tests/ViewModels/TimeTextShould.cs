// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class TimeTextShould
{
    private static DateOnly D(string day) => DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("2026-12-22", "Yesterday")]
    [InlineData("2026-12-18", "Five days ago")]
    [InlineData("2026-12-16", "A week ago today")]
    [InlineData("2026-12-15", "A week ago")]
    [InlineData("2026-11-25", "Four weeks ago")]
    [InlineData("2026-11-23", "A month ago today")]
    [InlineData("2026-11-20", "A month ago")]
    [InlineData("2026-03-14", "Nine months ago")]
    [InlineData("2026-01-05", "Eleven months ago")]
    [InlineData("2025-12-26", "A year ago this week")]
    [InlineData("2025-12-23", "A year ago today")]
    [InlineData("2025-12-20", "A year ago this week")]
    [InlineData("2025-12-19", "A year ago")]
    [InlineData("2024-12-24", "Two years ago this week")]
    [InlineData("2024-12-23", "Two years ago today")]
    [InlineData("2025-01-10", "A year ago")]
    [InlineData("2011-12-23", "15 years ago today")]
    public void SayHowLongAgoADayWas(string day, string expected) =>
        Assert.Equal(expected, TimeText.Ago(D(day), D("2026-12-23")));

    [Theory]
    [InlineData("2025-12-23", "The next day")]
    [InlineData("2025-12-21", "The day before")]
    [InlineData("2025-12-24", "Two days later")]
    [InlineData("2026-01-04", "Thirteen days later")]
    [InlineData("2026-01-05", "Two weeks later")]
    [InlineData("2025-11-22", "A month earlier")]
    [InlineData("2025-10-01", "Two months earlier")]
    [InlineData("2027-12-22", "Two years later")]
    public void SayHowFarOneDayIsFromAnother(string to, string expected) =>
        Assert.Equal(expected, TimeText.Step(D("2025-12-22"), D(to)));

    [Theory]
    [InlineData("2025-12-26", "26 December")]
    [InlineData("2026-01-14", "14 January 2026")]
    public void NameTheYearBesideADayOfAnother(string day, string expected) =>
        Assert.Equal(expected, TimeText.DayBeside(D(day), D("2025-12-22")));
}
