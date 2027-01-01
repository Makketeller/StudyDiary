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
/// Draws the app in a theme, with Puff dressed or not there at all, and keeps
/// the choices in the settings. It never asks what the system is set to
/// (DESIGN §10).
/// </summary>
internal sealed class ThemeKeeper : IThemeKeeper
{
    // Look.axaml hides every Puff by it.
    internal const string ShowsPuffResource = "ShowsPuff";
    // And dresses every Puff by this one.
    internal const string OutfitResource = "PuffOutfit";

    // SessionView asks for these when a review is over.
    internal const string DancesResource = "PuffDances";
    internal const string ConfettiResource = "ThrowsConfetti";

    private readonly Application _app;
    private readonly AppSettings _settings;
    private readonly TimeProvider _clock;

    public ThemeKeeper(Application app, AppSettings settings, TimeProvider clock)
    {
        _app = app;
        _settings = settings;
        _clock = clock;

        ThemeColours.AddTo(app);
        Current = Theme.Named(settings.Theme);
        Show();
        _app.Resources[ShowsPuffResource] = settings.ShowsPuff;
        _app.Resources[DancesResource] = settings.PuffDances;
        _app.Resources[ConfettiResource] = settings.ThrowsConfetti;
        Wardrobe = WardrobeIn(settings.PuffsClothes);
        Dress();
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

    public Wardrobe Wardrobe { get; private set; }

    public Task UseAsync(Wardrobe wardrobe)
    {
        Wardrobe = wardrobe;
        Dress();
        return _settings.SetPuffsClothesAsync(new(
            wardrobe.Picked.Key, wardrobe.PickedOn, wardrobe.Birthday?.ToString(), wardrobe.DressesForTheDay));
    }

    public bool PuffDances => _settings.PuffDances;

    public Task LetPuffDanceAsync(bool dances)
    {
        _app.Resources[DancesResource] = dances;
        return _settings.SetPuffDancesAsync(dances);
    }

    public bool ThrowsConfetti => _settings.ThrowsConfetti;

    public Task ThrowConfettiAsync(bool throws)
    {
        _app.Resources[ConfettiResource] = throws;
        return _settings.SetThrowsConfettiAsync(throws);
    }

    public void NoticeANewDay() => Dress();

    // What the file says that the app doesn't know is as if it weren't there.
    private static Wardrobe WardrobeIn(PuffsClothes clothes) => new()
    {
        Picked = Outfit.Of(clothes.Outfit),
        PickedOn = clothes.PickedOn,
        Birthday = YearlyDay.Read(clothes.Birthday),
        DressesForTheDay = clothes.DressesForTheDay,
    };

    private void Dress() => _app.Resources[OutfitResource] =
        Wardrobe.WornOn(DateOnly.FromDateTime(_clock.GetLocalNow().DateTime));

    private void Show() => _app.RequestedThemeVariant = ThemeColours.VariantOf(Current);
}
