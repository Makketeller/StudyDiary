// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App;

/// <summary>
/// Draws the app in a theme, with Puff or without, and keeps both choices in the settings. It never
/// asks what the system is set to (DESIGN §10).
/// </summary>
internal sealed class ThemeKeeper : IThemeKeeper
{
    // Look.axaml hides every Puff by it.
    internal const string ShowsPuffResource = "ShowsPuff";

    private readonly Application _app;
    private readonly AppSettings _settings;

    public ThemeKeeper(Application app, AppSettings settings)
    {
        _app = app;
        _settings = settings;

        ThemeColours.AddTo(app);
        Current = Theme.Named(settings.Theme);
        Show();
        _app.Resources[ShowsPuffResource] = settings.ShowsPuff;
    }

    public Theme Current { get; private set; }

    public Task UseAsync(Theme theme)
    {
        Current = theme;
        Show();
        return _settings.SetThemeAsync(theme.Name);
    }

    public bool ShowsPuff => _settings.ShowsPuff;

    public Task ShowPuffAsync(bool shows)
    {
        _app.Resources[ShowsPuffResource] = shows;
        return _settings.SetShowsPuffAsync(shows);
    }

    private void Show() => _app.RequestedThemeVariant = ThemeColours.VariantOf(Current);
}
