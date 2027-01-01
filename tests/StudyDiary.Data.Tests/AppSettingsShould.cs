// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data.Tests;

public class AppSettingsShould : IDisposable
{
    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    private string SettingsPath => Path.Combine(_profile.Root, "settings.json");

    private Task<AppSettings> LoadAsync() => AppSettings.LoadAsync(_profile.Folder);

    [Fact]
    public async Task HaveNoBackupFolderUntilOneIsChosen()
    {
        var settings = await LoadAsync();

        Assert.Null(settings.AutomaticBackupFolder);
        Assert.False(settings.CouldNotBeRead);
        Assert.False(File.Exists(SettingsPath));
    }

    [Fact]
    public async Task RememberTheBackupFolder()
    {
        await (await LoadAsync()).SetAutomaticBackupFolderAsync(_profile.Chosen);

        Assert.Equal(_profile.Chosen, (await LoadAsync()).AutomaticBackupFolder);
    }

    // Someone looking for old backups points at the folder they are in.
    [Theory]
    [InlineData("Inse backups")]
    [InlineData("Inse backups", "default-3f2a9c1e")]
    [InlineData("StudyDiary backups")]
    public async Task TakeAFolderTheAppMadeForTheOneItIsIn(params string[] inside)
    {
        var chosen = Path.Combine([_profile.Chosen, .. inside]);

        await (await LoadAsync()).SetAutomaticBackupFolderAsync(chosen);

        Assert.Equal(_profile.Chosen, (await LoadAsync()).AutomaticBackupFolder);
    }

    [Fact]
    public async Task ForgetTheBackupFolderWhenItIsTurnedOff()
    {
        await (await LoadAsync()).SetAutomaticBackupFolderAsync(_profile.Chosen);
        await (await LoadAsync()).SetAutomaticBackupFolderAsync(null);

        Assert.Null((await LoadAsync()).AutomaticBackupFolder);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{ "automaticBackupFolder": 3 }""")]
    public async Task StartWithNothingSetWhenTheFileCannotBeRead(string content)
    {
        File.WriteAllText(SettingsPath, content);

        var settings = await LoadAsync();

        Assert.True(settings.CouldNotBeRead);
        Assert.Null(settings.AutomaticBackupFolder);
        Assert.Equal(content, File.ReadAllText(SettingsPath));
    }

    [Fact]
    public async Task ReplaceAnUnreadableFileOnceASettingIsChosen()
    {
        File.WriteAllText(SettingsPath, "not json");
        var settings = await LoadAsync();

        await settings.SetAutomaticBackupFolderAsync(_profile.Chosen);

        Assert.False(settings.CouldNotBeRead);
        Assert.Equal(_profile.Chosen, (await LoadAsync()).AutomaticBackupFolder);
    }

    [Fact]
    public async Task KeepASettingFromAnotherVersion()
    {
        File.WriteAllText(SettingsPath, """{ "windowWidth": 900 }""");

        await (await LoadAsync()).SetAutomaticBackupFolderAsync(_profile.Chosen);

        Assert.Contains("\"windowWidth\": 900", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public async Task HaveNoThemeAndNoWindowUntilTheyAreSet()
    {
        var settings = await LoadAsync();

        Assert.Null(settings.Theme);
        Assert.Null(settings.Window);
    }

    [Fact]
    public async Task RememberTheTheme()
    {
        await (await LoadAsync()).SetThemeAsync("Dune");

        Assert.Equal("Dune", (await LoadAsync()).Theme);
    }

    [Fact]
    public async Task ShowPuffUntilTurnedOffAndRememberIt()
    {
        Assert.True((await LoadAsync()).ShowsPuff);

        await (await LoadAsync()).SetShowsPuffAsync(false);
        Assert.False((await LoadAsync()).ShowsPuff);

        await (await LoadAsync()).SetShowsPuffAsync(true);
        Assert.True((await LoadAsync()).ShowsPuff);
    }

    [Fact]
    public async Task RememberWhatPuffWears()
    {
        var nothing = (await LoadAsync()).PuffsClothes;
        Assert.Equal(new PuffsClothes(null, null, null, DressesForTheDay: true), nothing);
        var chosen = new PuffsClothes("wizard", new DateOnly(2026, 12, 31), "03-14", DressesForTheDay: false);

        await (await LoadAsync()).SetPuffsClothesAsync(chosen);

        Assert.Equal(chosen, (await LoadAsync()).PuffsClothes);
    }

    [Fact]
    public async Task RememberWhetherPuffDancesAndThrowsConfetti()
    {
        var settings = await LoadAsync();
        Assert.True(settings.PuffDances && settings.ThrowsConfetti);

        await settings.SetPuffDancesAsync(false);
        Assert.False((await LoadAsync()).PuffDances);
        Assert.True((await LoadAsync()).ThrowsConfetti);

        await (await LoadAsync()).SetThrowsConfettiAsync(false);
        Assert.False((await LoadAsync()).ThrowsConfetti);
    }

    [Fact]
    public async Task RememberThatQuickCaptureWasGivenKeys()
    {
        var settings = await LoadAsync();
        Assert.False(settings.HasSetCaptureKeys);

        await settings.RememberCaptureKeysWereSetAsync();

        Assert.True((await LoadAsync()).HasSetCaptureKeys);
    }

    [Fact]
    public async Task RememberTheFolderOfTheProgramAndTheVersionThatWasThere()
    {
        var settings = await LoadAsync();
        Assert.Null(settings.ProgramFolder);
        Assert.Null(settings.VersionLastPlaced);

        await settings.SetProgramFolderAsync(_profile.Chosen);
        await settings.RememberVersionPlacedAsync("1.1.0");

        settings = await LoadAsync();
        Assert.Equal(_profile.Chosen, settings.ProgramFolder);
        Assert.Equal("1.1.0", settings.VersionLastPlaced);
    }

    [Fact]
    public async Task RememberThatTheAppMenuWasOffered()
    {
        var settings = await LoadAsync();
        Assert.False(settings.HasAnsweredAppMenuOffer);

        await settings.RememberAppMenuOfferWasAnsweredAsync();

        Assert.True((await LoadAsync()).HasAnsweredAppMenuOffer);
    }

    [Fact]
    public async Task RememberWhereTheWindowWas()
    {
        var window = new WindowPlacement(-1200, 40, 1100.5, 700, IsMaximized: true);

        await (await LoadAsync()).RememberWindowAsync(window);

        Assert.Equal(window, (await LoadAsync()).Window);
    }

    [Fact]
    public async Task KeepTheOtherSettingsWhenOneIsSet()
    {
        var settings = await LoadAsync();
        await settings.SetAutomaticBackupFolderAsync(_profile.Chosen);
        await settings.SetThemeAsync("Dune");

        await settings.RememberWindowAsync(new WindowPlacement(0, 0, 900, 600, IsMaximized: false));

        var loaded = await LoadAsync();
        Assert.Equal(_profile.Chosen, loaded.AutomaticBackupFolder);
        Assert.Equal("Dune", loaded.Theme);
    }

    // Closing the app is not choosing a setting.
    [Fact]
    public async Task LeaveAnUnreadableFileAloneWhenTheWindowIsRemembered()
    {
        File.WriteAllText(SettingsPath, "not json");

        await (await LoadAsync()).RememberWindowAsync(
            new WindowPlacement(0, 0, 900, 600, IsMaximized: false));

        Assert.Equal("not json", File.ReadAllText(SettingsPath));
    }

    // Where papers were left

    [Fact]
    public async Task RememberWhereEachPaperWasLeft()
    {
        var (one, two) = (Guid.NewGuid(), Guid.NewGuid());
        var settings = await LoadAsync();
        Assert.Null(settings.PlaceIn(one));

        await settings.RememberPlaceAsync(one, new ReadingPlace(5, 0.25, 1.5));
        await settings.RememberPlaceAsync(two, new ReadingPlace(2));
        await settings.RememberPlaceAsync(one, new ReadingPlace(6, -0.01));

        var loaded = await LoadAsync();
        Assert.Equal(new ReadingPlace(6, -0.01), loaded.PlaceIn(one));
        Assert.Equal(new ReadingPlace(2), loaded.PlaceIn(two));
        Assert.Null(loaded.PlaceIn(Guid.NewGuid()));
    }

    // Closing a paper is not choosing a setting either.
    [Fact]
    public async Task LeaveAnUnreadableFileAloneWhenAPlaceIsRemembered()
    {
        File.WriteAllText(SettingsPath, "not json");

        await (await LoadAsync()).RememberPlaceAsync(Guid.NewGuid(), new ReadingPlace(5));

        Assert.Equal("not json", File.ReadAllText(SettingsPath));
    }

    // Which old days were shown

    [Fact]
    public async Task RememberTheOldDaysShown()
    {
        var settings = await LoadAsync();
        Assert.Empty(settings.ShownDays);
        var shown = new Dictionary<DateOnly, DateOnly>
        {
            [new(2025, 12, 22)] = new(2026, 12, 23),
            [new(2026, 3, 14)] = new(2026, 12, 20),
        };

        await settings.RememberShownDaysAsync(shown);
        shown.Clear();

        var loaded = await LoadAsync();
        Assert.Equal(2, loaded.ShownDays.Count);
        Assert.Equal(new DateOnly(2026, 12, 23), loaded.ShownDays[new(2025, 12, 22)]);
        Assert.Contains("\"2025-12-22\": \"2026-12-23\"", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public async Task LeaveAnUnreadableFileAloneWhenADayIsShown()
    {
        File.WriteAllText(SettingsPath, "not json");

        await (await LoadAsync()).RememberShownDaysAsync(new Dictionary<DateOnly, DateOnly>());

        Assert.Equal("not json", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public async Task RememberHowLargeEachTextIs()
    {
        var settings = await LoadAsync();
        Assert.Null(settings.ZoomOf("question"));

        await settings.RememberZoomAsync("question", 80);
        await settings.RememberZoomAsync("page", 125);

        var loaded = await LoadAsync();
        Assert.Equal((80, 125, null), (loaded.ZoomOf("question"), loaded.ZoomOf("page"), loaded.ZoomOf("answer")));
    }

    [Fact]
    public async Task LeaveAnUnreadableFileAloneWhenATextIsMadeLarger()
    {
        File.WriteAllText(SettingsPath, "not json");
        var settings = await LoadAsync();

        await settings.RememberZoomAsync("page", 125);

        Assert.Equal(125, settings.ZoomOf("page"));
        Assert.Equal("not json", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public async Task KnowNothingOfTheGuidesUntilTheyAreUsed()
    {
        var settings = await LoadAsync();

        Assert.False(settings.HasBeenWelcomed);
        Assert.True(settings.ShowsTips);
        Assert.False(settings.HasSeenTip("symbols"));
        Assert.Equal(0, settings.GuideStepIn("science"));
        Assert.False(settings.HasFinishedChapter("science"));
        Assert.False(File.Exists(SettingsPath));
    }

    [Fact]
    public async Task RememberWhatWasSeenOfTheGuides()
    {
        var settings = await LoadAsync();
        await settings.RememberWelcomeAsync();
        await settings.SetShowsTipsAsync(false);
        await settings.RememberTipAsync("symbols");
        await settings.RememberGuideStepAsync("science", 3);
        await settings.RememberGuideStepAsync("writing", 2);
        await settings.RememberFinishedChapterAsync("writing");

        var again = await LoadAsync();

        Assert.True(again.HasBeenWelcomed);
        Assert.False(again.ShowsTips);
        Assert.True(again.HasSeenTip("symbols"));
        Assert.False(again.HasSeenTip("search"));
        Assert.Equal(3, again.GuideStepIn("science"));
        // A finished chapter begins at its start again.
        Assert.Equal(0, again.GuideStepIn("writing"));
        Assert.True(again.HasFinishedChapter("writing"));
        Assert.False(again.HasFinishedChapter("science"));
    }

    [Fact]
    public async Task LeaveAnUnreadableFileAloneWhenTheGuidesAreUsed()
    {
        File.WriteAllText(SettingsPath, "{ broken");
        var settings = await LoadAsync();

        await settings.RememberWelcomeAsync();
        await settings.RememberTipAsync("symbols");
        await settings.RememberGuideStepAsync("science", 3);
        await settings.RememberFinishedChapterAsync("science");

        Assert.Equal("{ broken", File.ReadAllText(SettingsPath));
        // Known until the app closes, so that nothing is said twice.
        Assert.True(settings.HasSeenTip("symbols"));
        Assert.True(settings.HasFinishedChapter("science"));
    }

    [Fact]
    public async Task EndOnTheLastThemeWhenManyAreTriedAtOnce()
    {
        var settings = await LoadAsync();

        await Task.WhenAll(
            Enumerable.Range(1, 20).Select(i => settings.SetThemeAsync($"Theme {i}")));

        Assert.Equal("Theme 20", (await LoadAsync()).Theme);
    }

    [Fact]
    public async Task RememberTheSizeOfASession()
    {
        Assert.Null((await LoadAsync()).SessionSize);

        await (await LoadAsync()).SetSessionSizeAsync(20);

        Assert.Equal(20, (await LoadAsync()).SessionSize);
    }

    [Fact]
    public async Task KeepTheFewestCopiesUntilMoreAreAskedFor()
    {
        Assert.Equal(RecoveryDepth.Fewest, (await LoadAsync()).RecoveryCopiesKept);

        await (await LoadAsync()).SetRecoveryCopiesKeptAsync(100);

        Assert.Equal(100, (await LoadAsync()).RecoveryCopiesKept);
    }

    // None kept would switch off the way back from a damaged file.
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(24)]
    public async Task NeverKeepFewerCopiesThanTheFewest(int written)
    {
        File.WriteAllText(SettingsPath, $$"""{ "recoveryCopiesKept": {{written}} }""");

        Assert.Equal(RecoveryDepth.Fewest, (await LoadAsync()).RecoveryCopiesKept);
    }

    [Fact]
    public async Task NotSayHowManyCopiesToKeepWhenTheFileCannotBeRead()
    {
        File.WriteAllText(SettingsPath, "not json");

        Assert.Null((await LoadAsync()).RecoveryCopiesKept);
    }
}
