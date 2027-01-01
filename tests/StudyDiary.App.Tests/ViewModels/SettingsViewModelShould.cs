// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data.Tests;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

public class SettingsViewModelShould
{
    private readonly FakeThemeKeeper _themes = new();
    private readonly FakeSessionSize _sessionSize = new();

    [Fact]
    public async Task StartOnTheThemeInUse()
    {
        await _themes.UseAsync(Theme.Named("Dune"));

        Assert.Equal("Dune", (await TheSettings()).Selected.Name);
    }

    [Fact]
    public async Task UseAPickedThemeAtOnceAndStayOpen()
    {
        var diary = await ADiary();
        diary.ToggleSettings();
        var announced = new List<string?>();
        diary.Settings!.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        await diary.Settings.PickAsync(Theme.Named("Peach"));

        Assert.Equal("Peach", _themes.Current.Name);
        Assert.NotNull(diary.Settings);
        Assert.Contains(nameof(SettingsViewModel.Selected), announced);
    }

    [Fact]
    public async Task SayWhenTheThemeCouldNotBeRemembered()
    {
        var settings = await TheSettings();
        _themes.Failure = new IOException("The disk is full.");

        await settings.PickAsync(Theme.Named("Peach"));

        Assert.Equal("The theme couldn't be remembered. The disk is full.", settings.Problem);
        Assert.Equal("Peach", settings.Selected.Name);
    }

    [Fact]
    public async Task DropTheProblemOnceAThemeIsRemembered()
    {
        var settings = await TheSettings();
        _themes.Failure = new IOException("The disk is full.");
        await settings.PickAsync(Theme.Named("Peach"));
        _themes.Failure = null;

        await settings.PickAsync(Theme.Named("Dune"));

        Assert.Null(settings.Problem);
    }

    [Fact]
    public async Task ShowPuffUntilTurnedOff()
    {
        var settings = await TheSettings();
        Assert.True(settings.ShowsPuff);

        await settings.ShowPuffAsync(false);

        Assert.False(settings.ShowsPuff);
        Assert.False(_themes.ShowsPuff);
    }

    [Fact]
    public async Task SayWhenHidingPuffCouldNotBeRemembered()
    {
        var settings = await TheSettings();
        _themes.Failure = new IOException("The disk is full.");

        await settings.ShowPuffAsync(false);

        Assert.Equal("Your choice couldn't be remembered. The disk is full.", settings.Problem);
        Assert.False(settings.ShowsPuff);
    }

    [Fact]
    public async Task UseAPickedSessionSizeAndSayWhenItCouldNotBeRemembered()
    {
        var settings = await TheSettings();
        Assert.Equal(10, settings.SessionSize);
        _sessionSize.Failure = new IOException("The disk is full.");

        await settings.UseSessionSizeAsync(20);

        Assert.Equal(20, settings.SessionSize);
        Assert.Equal("Your choice couldn't be remembered. The disk is full.", settings.Problem);
    }

    [Fact]
    public async Task OpenWhatPuffWearsAndNameItOnceBack()
    {
        // The clock below stands at Christmas.
        var settings = await TheSettings();
        Assert.Equal("Christmas", settings.Worn);
        settings.OpenWardrobe();
        await settings.Wardrobe!.PickAsync(Outfit.Of("wizard"));
        var announced = new List<string?>();
        settings.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        settings.Wardrobe.Close();

        Assert.Null(settings.Wardrobe);
        Assert.Equal("Wizard", settings.Worn);
        Assert.Contains(nameof(SettingsViewModel.Worn), announced);
    }

    [Fact]
    public async Task DressPuffForANewDayInAnAppLeftOpen()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));
        var diary = await ADiary(clock);
        diary.NoticeANewDay();
        Assert.Equal(0, _themes.NewDays);

        clock.Advance(TimeSpan.FromDays(1));
        diary.NoticeANewDay();

        Assert.Equal(1, _themes.NewDays);
    }

    [Fact]
    public async Task GoAwayWhenClosed()
    {
        var diary = await ADiary();
        diary.ToggleSettings();

        diary.Settings!.Close();

        Assert.Null(diary.Settings);
    }

    private async Task<SettingsViewModel> TheSettings()
    {
        var diary = await ADiary();
        diary.ToggleSettings();
        return diary.Settings!;
    }

    // Made the way the app makes one: by the diary.
    private Task<DiaryViewModel> ADiary(TimeProvider? clock = null) =>
        DiaryViewModel.LoadAsync(
            new InMemoryEntryStore([]),
            clock ?? new ManualTimeProvider(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero)),
            new LeitnerScheduler(), LeitnerLadder.Default, new Random(1), new FakeDiaryKeeper(),
            new FakeFilePicker(), _themes, new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), _sessionSize, new FakeGuideKeeper());
}
