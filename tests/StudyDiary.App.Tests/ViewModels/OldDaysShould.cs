// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class OldDaysShould
{
    private static readonly DateOnly Today = new(2026, 12, 23);

    private readonly Dictionary<DateOnly, int> _written = [];
    private readonly Dictionary<DateOnly, DateOnly> _shown = [];

    private OldDays Days(DateOnly? today = null) => new(_written, _shown, today ?? Today);

    private DateOnly? Opened(DateOnly? today = null) => Days(today).ToOpenOn(new Random(1));

    private static DateOnly D(int year, int month, int day) => new(year, month, day);

    // Opening

    [Fact]
    public void OpenOnTheFullestDayAroundTheDateAYearAgo()
    {
        _written[D(2025, 12, 22)] = 4;
        _written[D(2025, 12, 23)] = 1;
        _written[D(2025, 12, 27)] = 9; // four days off
        _written[D(2026, 11, 23)] = 9;

        Assert.Equal(D(2025, 12, 22), Opened());
    }

    [Theory]
    [InlineData(20)]
    [InlineData(23)]
    [InlineData(26)]
    public void FindADayAlsoWhenTheDateItselfWasMissed(int visited)
    {
        _written[D(2025, 12, 23)] = 3;

        Assert.Equal(D(2025, 12, 23), Opened(D(2026, 12, visited)));
    }

    [Fact]
    public void PreferTheDateItselfAmongEquallyFullDays()
    {
        _written[D(2025, 12, 21)] = _written[D(2025, 12, 23)] = _written[D(2025, 12, 25)] = 2;

        Assert.Equal(D(2025, 12, 23), Opened());
    }

    [Fact]
    public void GoOnToADayNotShownYet()
    {
        DateOnly[] expected =
            [D(2025, 12, 22), D(2025, 12, 25), D(2024, 12, 23), D(2026, 6, 24), D(2026, 11, 22), D(2026, 12, 15)];
        foreach (var day in expected)
            _written[day] = 1;
        _written[expected[0]] = 5;

        var opened = new List<DateOnly?>();
        for (var i = 0; i < expected.Length; i++)
        {
            var day = Opened();
            opened.Add(day);
            _shown[day!.Value] = Today;
        }

        Assert.Equal(expected.Cast<DateOnly?>(), opened);
    }

    [Fact]
    public void TakeAnyOldDayWhenNoneIsAroundADate()
    {
        _written[D(2026, 12, 9)] = 1;

        Assert.Equal(D(2026, 12, 9), Opened());
    }

    [Fact]
    public void HaveNothingInTheFirstWeek()
    {
        Assert.Null(Opened());

        _written[Today] = _written[D(2026, 12, 17)] = 3;
        Assert.Null(Opened());

        _written[D(2026, 12, 16)] = 1;
        Assert.Equal(D(2026, 12, 16), Opened());
    }

    [Fact]
    public void RepeatTheDayNotShownForLongestWhenAllWereShown()
    {
        _written[D(2025, 12, 23)] = _written[D(2026, 3, 14)] = 1;
        _shown[D(2025, 12, 23)] = D(2026, 12, 20);
        _shown[D(2026, 3, 14)] = D(2026, 12, 1);

        Assert.Equal(D(2026, 3, 14), Opened());
    }

    [Fact]
    public void ShowADayAgainAfterHalfAYear()
    {
        _written[D(2025, 12, 23)] = _written[D(2026, 3, 14)] = 1;
        _shown[D(2025, 12, 23)] = D(2026, 6, 23);

        Assert.Equal(D(2025, 12, 23), Opened());
    }

    // 29 February has no date of its own in most years.
    [Fact]
    public void ManageALeapDay()
    {
        _written[D(2027, 2, 28)] = 1;

        Assert.Equal(D(2027, 2, 28), Opened(D(2028, 2, 29)));
    }

    // Another day

    [Fact]
    public void ReachEveryDayBeforeRepeatingOne()
    {
        for (var i = 0; i < 30; i++)
            _written[D(2026, 1, 1).AddDays(i * 5)] = 1;

        var random = new Random(1);
        DateOnly? current = null;
        var met = new HashSet<DateOnly>();
        for (var i = 0; i < 30; i++)
        {
            current = Days().AnyBut(current, random);
            Assert.True(met.Add(current!.Value));
            _shown[current.Value] = Today;
        }

        Assert.NotEqual(current, Days().AnyBut(current, random));
    }

    [Fact]
    public void HaveNoOtherDayThanTheOnlyOne()
    {
        var only = D(2026, 3, 14);
        _written[only] = 1;

        Assert.Null(Days().AnyBut(only, new Random(1)));
        Assert.False(Days().HasOtherThan(only));
        Assert.True(Days().HasOtherThan(null));
    }

    // The days beside it

    [Fact]
    public void SkipDaysWithNothingOnThem()
    {
        _written[D(2025, 12, 20)] = _written[D(2025, 12, 22)] = _written[D(2026, 1, 5)] = 1;

        Assert.Equal(D(2025, 12, 20), Days().Before(D(2025, 12, 22)));
        Assert.Equal(D(2026, 1, 5), Days().After(D(2025, 12, 22)));
        Assert.Null(Days().Before(D(2025, 12, 20)));
        Assert.Null(Days().After(D(2026, 1, 5)));
    }

    [Fact]
    public void LeadUpToYesterdayAndNotToToday()
    {
        _written[D(2026, 12, 16)] = _written[D(2026, 12, 22)] = _written[Today] = 1;

        Assert.Equal(D(2026, 12, 22), Days().After(D(2026, 12, 16)));
        Assert.Null(Days().After(D(2026, 12, 22)));
    }

    // Around a day

    [Fact]
    public void ListTheDaysAroundOneWithTheirPlaces()
    {
        for (var day = 1; day <= 9; day++)
            _written[D(2026, 5, day)] = 1;
        _written[Today] = 1;

        Assert.Equal(
            [(D(2026, 5, 3), 2), (D(2026, 5, 4), 3), (D(2026, 5, 5), 4), (D(2026, 5, 6), 5), (D(2026, 5, 7), 6)],
            Days().Around(D(2026, 5, 5), 2));
        Assert.Equal([0, 1, 2], Days().Around(D(2026, 5, 1), 2).Select(day => day.Place));
        Assert.Equal([D(2026, 5, 8), D(2026, 5, 9)], Days().Around(D(2026, 5, 9), 1).Select(day => day.Day));
        Assert.Empty(Days().Around(D(2026, 5, 20), 2));
    }
}
