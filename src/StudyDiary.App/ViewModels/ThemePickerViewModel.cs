// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Picking a theme (DESIGN §10). A pick is used at once and the picker stays
/// open, so several can be tried on the diary behind it.
/// </summary>
public sealed class ThemePickerViewModel : ViewModelBase
{
    private readonly IThemeKeeper _themes;
    private readonly Action _finished;

    private string? _problem;

    internal ThemePickerViewModel(IThemeKeeper themes, Action finished)
    {
        _themes = themes;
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

    /// <summary>Why the theme was not remembered, or null.</summary>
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

        try
        {
            var picking = _themes.UseAsync(theme);
            OnPropertyChanged(nameof(Selected));
            await picking;
            Problem = null;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = $"The theme couldn't be remembered. {e.Message}";
        }
    }

    public void Close() => _finished();
}
