// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What can be set about the app itself: its theme, whether Puff shows, what
/// it wears, whether the computer's app menu has it, which folder it is in (DESIGN §10),
/// and how many entries a review has (DESIGN §4). A change is used at once and the settings stay open, so
/// several themes can be tried on the diary behind them.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly IThemeKeeper _themes;
    private readonly TimeProvider _clock;
    private readonly ISessionSize _sessionSize;
    private readonly Action _finished;

    private WardrobeViewModel? _wardrobe;
    private string? _problem;

    internal SettingsViewModel(
        IThemeKeeper themes, TimeProvider clock, ISessionSize sessionSize, AppMenuViewModel? appMenu,
        ProgramPlaceViewModel? programPlace, Action finished)
    {
        _themes = themes;
        _clock = clock;
        _sessionSize = sessionSize;
        AppMenu = appMenu;
        ProgramPlace = programPlace;
        _finished = finished;
    }

    public IReadOnlyList<Theme> Themes => Theme.All;

    public Theme Selected
    {
        get => _themes.Current;
        // Bound to the list, which picks by setting: like a bound method it
        // only starts the work (ARCHITECTURE).
        set => Pick(value);
    }

    /// <summary>Whether Puff, the bird, is on the pages.</summary>
    public bool ShowsPuff
    {
        get => _themes.ShowsPuff;
        // Bound to the check box, like the theme.
        set => ShowPuff(value);
    }

    /// <summary>The name of what Puff wears today.</summary>
    public string Worn =>
        _themes.Wardrobe.WornOn(DateOnly.FromDateTime(_clock.GetLocalNow().DateTime)).Name;

    /// <summary>What Puff can wear, in place of the other settings, or null.</summary>
    public WardrobeViewModel? Wardrobe
    {
        get => _wardrobe;
        private set => SetField(ref _wardrobe, value);
    }

    public void OpenWardrobe() => Wardrobe = new WardrobeViewModel(_themes, _clock, finished: () =>
    {
        Wardrobe = null;
        OnPropertyChanged(nameof(Worn));
    });

    public IReadOnlyList<int> SessionSizesOffered => SessionSizes.Choices;

    /// <summary>How many entries a review has before it offers to stop.</summary>
    public int SessionSize
    {
        get => _sessionSize.Entries;
        // Bound to the list, like the theme.
        set => UseSessionSize(value);
    }

    /// <summary>Null where the app can't put itself in one.</summary>
    public AppMenuViewModel? AppMenu { get; }

    /// <summary>Null for a copy of the app that has no file to move.</summary>
    public ProgramPlaceViewModel? ProgramPlace { get; }

    /// <summary>Why the latest choice was not remembered, or null.</summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    public async void Pick(Theme theme) => await PickAsync(theme);

    public async Task PickAsync(Theme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        if (theme == _themes.Current)
            return;

        await RememberAsync("The theme", _themes.UseAsync(theme), nameof(Selected));
    }

    private async void ShowPuff(bool shows) => await ShowPuffAsync(shows);

    public async Task ShowPuffAsync(bool shows)
    {
        if (shows != _themes.ShowsPuff)
            await RememberAsync("Your choice", _themes.ShowPuffAsync(shows), nameof(ShowsPuff));
    }

    private async void UseSessionSize(int entries) => await UseSessionSizeAsync(entries);

    public async Task UseSessionSizeAsync(int entries)
    {
        if (entries != _sessionSize.Entries)
            await RememberAsync("Your choice", _sessionSize.UseAsync(entries), nameof(SessionSize));
    }

    // It is in use before it is kept, so the change is announced first.
    private async Task RememberAsync(string what, Task keeping, string property)
    {
        OnPropertyChanged(property);
        try
        {
            await keeping;
            Problem = null;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = $"{what} couldn't be remembered. {e.Message}";
        }
    }

    public void Close() => _finished();
}
