// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data.Tests;

namespace StudyDiary.App.Tests.ViewModels;

public class WardrobeViewModelShould
{
    private static readonly Outfit Wizard = Outfit.Of("wizard");

    private readonly FakeThemeKeeper _themes = new();
    private bool _isClosed;

    [Fact]
    public async Task PutOnWhatIsPickedAndShowItInItsOwnList()
    {
        var wardrobe = AWardrobe(2026, 9, 1);
        Assert.Equal(Outfit.None, wardrobe.WornAnyTime);
        Assert.Null(wardrobe.WornForADay);
        var announced = AnnouncedBy(wardrobe);

        await wardrobe.PickAsync(Wizard);

        Assert.Equal(Wizard, wardrobe.WornAnyTime);
        Assert.Equal(Wizard, _themes.Wardrobe.Picked);
        Assert.Contains(nameof(WardrobeViewModel.WornAnyTime), announced);

        await wardrobe.PickAsync(Outfit.Halloween);

        Assert.Null(wardrobe.WornAnyTime);
        Assert.Equal(Outfit.Halloween, wardrobe.WornForADay);
        Assert.Null(wardrobe.DressedForText);
    }

    [Fact]
    public async Task TurnTheDancesAndTheConfettiOffEachByItself()
    {
        var wardrobe = AWardrobe(2026, 9, 1);
        Assert.True(wardrobe.PuffDances && wardrobe.ThrowsConfetti);
        var announced = AnnouncedBy(wardrobe);

        await wardrobe.ThrowConfettiAsync(false);

        Assert.True(_themes.PuffDances);
        Assert.False(_themes.ThrowsConfetti);

        await wardrobe.LetDanceAsync(false);

        Assert.False(_themes.PuffDances);
        Assert.Equal([nameof(WardrobeViewModel.ThrowsConfetti), nameof(WardrobeViewModel.PuffDances)], announced);

        _themes.Failure = new IOException("The disk is full.");
        await wardrobe.LetDanceAsync(true);

        Assert.True(wardrobe.PuffDances);
        Assert.Equal("Your choice couldn't be remembered. The disk is full.", wardrobe.Problem);
    }

    // What the list says when its choice moves to the other one.
    [Fact]
    public async Task ChangeNothingWhenAListLosesItsChoice()
    {
        var wardrobe = AWardrobe(2026, 9, 1);
        await wardrobe.PickAsync(Wizard);

        wardrobe.WornForADay = null;
        wardrobe.WornAnyTime = null;

        Assert.Equal(Wizard, wardrobe.WornAnyTime);
    }

    [Fact]
    public async Task SayWhyPuffIsDressedUpAndWhatComesAfter()
    {
        var wardrobe = AWardrobe(2026, 12, 31);
        await _themes.UseAsync(new Wardrobe { Picked = Wizard });

        Assert.Equal(Outfit.NewYear, wardrobe.WornForADay);
        Assert.Equal("Puff is dressed for New Year until 3 January 2027. After that: Wizard.", wardrobe.DressedForText);

        await wardrobe.DressForTheDayAsync(false);

        Assert.Null(wardrobe.DressedForText);
        Assert.Equal(Wizard, wardrobe.WornAnyTime);
    }

    [Fact]
    public async Task TakeAMonthAndThenADayForTheBirthday()
    {
        var wardrobe = AWardrobe(2026, 9, 1);
        Assert.Equal(13, wardrobe.Months.Count);
        Assert.False(wardrobe.HasBirthday);
        Assert.Empty(wardrobe.Days);

        await wardrobe.ChooseMonthAsync(1);
        await wardrobe.ChooseDayAsync(31);

        Assert.Equal(new YearlyDay(1, 31), _themes.Wardrobe.Birthday);
        Assert.Equal(31, wardrobe.Days.Count);

        // February has no 31st.
        await wardrobe.ChooseMonthAsync(2);
        Assert.Equal((2, 29), (wardrobe.BirthdayMonth, wardrobe.BirthdayDay));

        await wardrobe.ChooseMonthAsync(0);
        Assert.Null(_themes.Wardrobe.Birthday);
        Assert.False(wardrobe.HasBirthday);
    }

    [Fact]
    public async Task DressForABirthdayThatIsNow()
    {
        var wardrobe = AWardrobe(2026, 9, 1);

        await wardrobe.ChooseMonthAsync(9);

        Assert.Equal(Outfit.Birthday, wardrobe.WornForADay);
        Assert.StartsWith("Puff is dressed for its birthday until 4 September.", wardrobe.DressedForText);
    }

    [Fact]
    public async Task SayWhenAChoiceCouldNotBeRemembered()
    {
        var wardrobe = AWardrobe(2026, 9, 1);
        _themes.Failure = new IOException("The disk is full.");

        await wardrobe.PickAsync(Wizard);

        Assert.Equal("Your choice couldn't be remembered. The disk is full.", wardrobe.Problem);
        Assert.Equal(Wizard, wardrobe.WornAnyTime);
    }

    [Fact]
    public void GoBackToTheOtherSettings()
    {
        AWardrobe(2026, 9, 1).Close();

        Assert.True(_isClosed);
    }

    private WardrobeViewModel AWardrobe(int year, int month, int day) => new(
        _themes, new ManualTimeProvider(new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero)),
        finished: () => _isClosed = true);

    private static List<string?> AnnouncedBy(WardrobeViewModel wardrobe)
    {
        var announced = new List<string?>();
        wardrobe.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        return announced;
    }
}
