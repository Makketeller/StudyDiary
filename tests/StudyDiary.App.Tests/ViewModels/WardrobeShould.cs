// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class WardrobeShould
{
    private static readonly Outfit StrawHat = Outfit.Of("strawHat");
    private static readonly Outfit Wizard = Outfit.Of("wizard");

    [Theory]
    [InlineData("2026-12-21", "2026-12-27", "christmas")]
    [InlineData("2026-12-28", "2027-01-03", "newYear")]
    [InlineData("2027-02-11", "2027-02-17", "valentine")]
    [InlineData("2026-10-28", "2026-11-03", "halloween")]
    [InlineData("2026-12-10", "2026-12-16", "lucia")]
    // Easter Sunday is 5 April 2026 and 28 March 2027, and 25 April 2038 is as late as it gets.
    [InlineData("2026-04-02", "2026-04-08", "easter")]
    [InlineData("2027-03-25", "2027-03-31", "easter")]
    [InlineData("2038-04-22", "2038-04-28", "easter")]
    // Midsummer Eve is 19 June 2026 and 25 June 2027.
    [InlineData("2026-06-16", "2026-06-22", "midsummer")]
    [InlineData("2027-06-22", "2027-06-28", "midsummer")]
    public void DressForAHolidayFromThreeDaysBeforeToThreeDaysAfter(string first, string last, string outfit)
    {
        var wardrobe = new Wardrobe { Picked = StrawHat };
        var (from, until) = (Day(first), Day(last));

        for (var day = from; day <= until; day = day.AddDays(1))
            Assert.Equal(outfit, wardrobe.WornOn(day).Key);

        Assert.NotEqual(outfit, wardrobe.WornOn(from.AddDays(-1)).Key);
        Assert.NotEqual(outfit, wardrobe.WornOn(until.AddDays(1)).Key);
    }

    [Fact]
    public void WearWhatWasPickedOnAnyOtherDay()
    {
        Assert.Equal(StrawHat, new Wardrobe { Picked = StrawHat }.WornOn(new(2026, 9, 1)));
        Assert.Equal(Outfit.None, new Wardrobe().WornOn(new(2026, 9, 1)));
    }

    [Theory]
    [InlineData(5, 14, "2026-05-11", "2026-05-17")]
    // Before Christmas, and before New Year from the other side of it.
    [InlineData(12, 24, "2026-12-21", "2026-12-27")]
    [InlineData(1, 2, "2026-12-30", "2027-01-05")]
    // A day that most years don't have.
    [InlineData(2, 29, "2027-02-25", "2027-03-03")]
    [InlineData(2, 29, "2028-02-26", "2028-03-03")]
    public void DressForItsBirthdayBeforeAnythingElse(int month, int day, string first, string last)
    {
        var wardrobe = new Wardrobe { Birthday = new YearlyDay(month, day) };

        for (var today = Day(first); today <= Day(last); today = today.AddDays(1))
            Assert.Equal(Outfit.Birthday, wardrobe.WornOn(today));

        Assert.NotEqual(Outfit.Birthday, wardrobe.WornOn(Day(first).AddDays(-1)));
        Assert.NotEqual(Outfit.Birthday, wardrobe.WornOn(Day(last).AddDays(1)));
    }

    [Fact]
    public void KeepWhatIsPickedDuringAHolidayUntilTheNextOne()
    {
        var wardrobe = new Wardrobe { Picked = StrawHat }.Pick(Wizard, new(2026, 12, 23));

        Assert.Equal(Wizard, wardrobe.WornOn(new(2026, 12, 23)));
        Assert.Equal(Wizard, wardrobe.WornOn(new(2026, 12, 27)));
        Assert.Equal(Outfit.NewYear, wardrobe.WornOn(new(2026, 12, 28)));
        Assert.Equal(Wizard, wardrobe.WornOn(new(2027, 1, 4)));
        Assert.Equal(Outfit.Christmas, wardrobe.WornOn(new(2027, 12, 24)));
    }

    [Fact]
    public void WearOnlyWhatIsPickedOnceToldTo()
    {
        var wardrobe = new Wardrobe { Picked = StrawHat, Birthday = new YearlyDay(12, 24) }.DressingForTheDay(false);

        Assert.Equal(StrawHat, wardrobe.WornOn(new(2026, 12, 24)));
    }

    // Each would otherwise do nothing that anybody can see.
    [Fact]
    public void DressAtOnceWhenTurnedOnOrGivenItsBirthdayToday()
    {
        var today = new DateOnly(2026, 12, 24);
        var picked = new Wardrobe().Pick(Wizard, today);

        Assert.Equal(Outfit.Christmas, picked.DressingForTheDay(false).DressingForTheDay(true).WornOn(today));
        Assert.Equal(Outfit.Birthday, picked.WithBirthday(new YearlyDay(12, 25), today).WornOn(today));
        // Another birthday has nothing to do with today.
        Assert.Equal(Wizard, picked.WithBirthday(new YearlyDay(5, 14), today).WornOn(today));
    }

    [Fact]
    public void FindAnOutfitByItsKeyAndNoneForOneItDoesNotKnow()
    {
        var all = Outfit.AnyTime.Concat(Outfit.ForADay).ToList();

        Assert.Equal(20, all.Count(outfit => outfit != Outfit.None));
        Assert.All(all, outfit => Assert.Same(outfit, Outfit.Of(outfit.Key)));
        Assert.Equal(Outfit.None, Outfit.Of("fromALaterVersion"));
        Assert.Equal(Outfit.None, Outfit.Of(null));
    }

    [Theory]
    [InlineData("03-14", 3, 14)]
    [InlineData("02-29", 2, 29)]
    public void ReadABirthdayAsItWasWritten(string written, int month, int day)
    {
        Assert.Equal(new YearlyDay(month, day), YearlyDay.Read(written));
        Assert.Equal(written, new YearlyDay(month, day).ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("02-30")]
    [InlineData("14 March")]
    public void HaveNoBirthdayWhereNoneIsWritten(string? written) => Assert.Null(YearlyDay.Read(written));

    private static DateOnly Day(string day) => DateOnly.ParseExact(day, "yyyy-MM-dd");
}
