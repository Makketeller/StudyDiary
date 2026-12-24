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

public class ThemePickerViewModelShould
{
    private readonly FakeThemeKeeper _themes = new();

    [Fact]
    public async Task StartOnTheThemeInUse()
    {
        await _themes.UseAsync(Theme.Named("Dune"));

        Assert.Equal("Dune", (await APicker()).Selected.Name);
    }

    [Fact]
    public async Task UseAPickedThemeAtOnceAndStayOpen()
    {
        var diary = await ADiary();
        diary.ToggleThemePicker();
        var announced = new List<string?>();
        diary.ThemePicker!.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        await diary.ThemePicker.PickAsync(Theme.Named("Peach"));

        Assert.Equal("Peach", _themes.Current.Name);
        Assert.NotNull(diary.ThemePicker);
        Assert.Contains(nameof(ThemePickerViewModel.Selected), announced);
    }

    [Fact]
    public async Task SayWhenTheThemeCouldNotBeRemembered()
    {
        var picker = await APicker();
        _themes.Failure = new IOException("The disk is full.");

        await picker.PickAsync(Theme.Named("Peach"));

        Assert.Equal("The theme couldn't be remembered. The disk is full.", picker.Problem);
        Assert.Equal("Peach", picker.Selected.Name);
    }

    [Fact]
    public async Task DropTheProblemOnceAThemeIsRemembered()
    {
        var picker = await APicker();
        _themes.Failure = new IOException("The disk is full.");
        await picker.PickAsync(Theme.Named("Peach"));
        _themes.Failure = null;

        await picker.PickAsync(Theme.Named("Dune"));

        Assert.Null(picker.Problem);
    }

    [Fact]
    public async Task GoAwayWhenClosed()
    {
        var diary = await ADiary();
        diary.ToggleThemePicker();

        diary.ThemePicker!.Close();

        Assert.Null(diary.ThemePicker);
    }

    private async Task<ThemePickerViewModel> APicker()
    {
        var diary = await ADiary();
        diary.ToggleThemePicker();
        return diary.ThemePicker!;
    }

    // Made the way the app makes one: by the diary.
    private Task<DiaryViewModel> ADiary() =>
        DiaryViewModel.LoadAsync(
            new InMemoryEntryStore([]),
            new ManualTimeProvider(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero)),
            new LeitnerScheduler(), LeitnerLadder.Default, new Random(1), new FakeDiaryKeeper(),
            new FakeFilePicker(), _themes, new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture());
}
