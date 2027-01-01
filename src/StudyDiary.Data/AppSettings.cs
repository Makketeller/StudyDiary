// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.Json;

namespace StudyDiary.Data;

/// <summary>
/// What belongs to this computer rather than to a diary, kept in
/// <c>settings.json</c> beside the profiles (DESIGN §7).
/// </summary>
public sealed class AppSettings
{
    private readonly string _path;
    private readonly SettingsDto _settings;

    // One write at a time: themes can be tried faster than they are saved.
    private readonly SemaphoreSlim _turn = new(1);

    private AppSettings(string path, SettingsDto settings, bool couldNotBeRead)
    {
        _path = path;
        _settings = settings;
        CouldNotBeRead = couldNotBeRead;
    }

    /// <summary>
    /// True when the file is there and cannot be read: the app runs with
    /// nothing set, says so, and leaves the file until a setting is chosen.
    /// </summary>
    public bool CouldNotBeRead { get; private set; }

    /// <summary>
    /// The folder the user chose for automatic backups, or null for none.
    /// </summary>
    public string? AutomaticBackupFolder => _settings.AutomaticBackupFolder;

    /// <summary>The name of the theme the user picked, or null for none.</summary>
    public string? Theme => _settings.Theme;

    /// <summary>Whether Puff, the bird, shows (DESIGN §10).</summary>
    public bool ShowsPuff => _settings.ShowsPuff != false;

    /// <summary>What Puff wears, as it was written.</summary>
    public PuffsClothes PuffsClothes => _settings.PuffsClothes is { } clothes
        ? new PuffsClothes(clothes.Outfit, clothes.PickedOn, clothes.Birthday, clothes.DressesForTheDay != false)
        : new PuffsClothes(Outfit: null, PickedOn: null, Birthday: null, DressesForTheDay: true);

    /// <summary>Whether Puff dances at the end of a review: until that is turned off.</summary>
    public bool PuffDances => _settings.PuffDances != false;

    public bool ThrowsConfetti => _settings.ThrowsConfetti != false;

    /// <summary>
    /// How many entries the user wants in one review, or null for none chosen.
    /// The number as it was written: what it may be is the screens' business
    /// (DESIGN §4).
    /// </summary>
    public int? SessionSize => _settings.SessionSize;

    /// <summary>
    /// How many of the newest recovery copies to keep, never fewer than
    /// <see cref="RecoveryDepth.Fewest"/>, or null while the file cannot be
    /// read: the choice is not known then, so no copy may go.
    /// </summary>
    public int? RecoveryCopiesKept => CouldNotBeRead
        ? null
        : RecoveryDepth.AtLeastTheFewest(_settings.RecoveryCopiesKept ?? RecoveryDepth.Fewest);

    /// <summary>Where the window was last, or null before the first close.</summary>
    public WindowPlacement? Window => _settings.Window is { } window
        ? new WindowPlacement(
            window.X, window.Y, window.Width, window.Height, window.IsMaximized)
        : null;

    /// <summary>The settings of the computer this profile is on.</summary>
    public static async Task<AppSettings> LoadAsync(string profileFolder)
    {
        var path = DataLayout.SettingsPath(profileFolder);
        if (!File.Exists(path))
            return new AppSettings(path, new SettingsDto(), couldNotBeRead: false);

        try
        {
            var settings = JsonSerializer.Deserialize(
                await File.ReadAllBytesAsync(path), StudyDiaryJson.Context.SettingsDto);

            return settings is null
                ? new AppSettings(path, new SettingsDto(), couldNotBeRead: true)
                : new AppSettings(path, settings, couldNotBeRead: false);
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return new AppSettings(path, new SettingsDto(), couldNotBeRead: true);
        }
    }

    public Task SetAutomaticBackupFolderAsync(string? folder)
    {
        _settings.AutomaticBackupFolder =
            folder is null ? null : AutomaticBackups.FolderMeantBy(folder);
        return SaveAsync();
    }

    public Task SetThemeAsync(string name)
    {
        _settings.Theme = name;
        return SaveAsync();
    }

    public Task SetShowsPuffAsync(bool shows)
    {
        _settings.ShowsPuff = shows;
        return SaveAsync();
    }

    public Task SetPuffsClothesAsync(PuffsClothes clothes)
    {
        ArgumentNullException.ThrowIfNull(clothes);

        _settings.PuffsClothes = new PuffsClothesDto
        {
            Outfit = clothes.Outfit,
            PickedOn = clothes.PickedOn,
            Birthday = clothes.Birthday,
            DressesForTheDay = clothes.DressesForTheDay,
        };
        return SaveAsync();
    }

    public Task SetPuffDancesAsync(bool dances)
    {
        _settings.PuffDances = dances;
        return SaveAsync();
    }

    public Task SetThrowsConfettiAsync(bool throws)
    {
        _settings.ThrowsConfetti = throws;
        return SaveAsync();
    }

    public Task SetSessionSizeAsync(int entries)
    {
        _settings.SessionSize = entries;
        return SaveAsync();
    }

    public Task SetRecoveryCopiesKeptAsync(int copies)
    {
        _settings.RecoveryCopiesKept = RecoveryDepth.AtLeastTheFewest(copies);
        return SaveAsync();
    }

    /// <summary>
    /// Remembers where the window is. The app does this by itself, so it
    /// leaves a file that cannot be read alone: only a setting the user
    /// chooses may replace one (DESIGN §7).
    /// </summary>
    public Task RememberWindowAsync(WindowPlacement window)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (CouldNotBeRead)
            return Task.CompletedTask;

        _settings.Window = new WindowPlacementDto
        {
            X = window.X,
            Y = window.Y,
            Width = window.Width,
            Height = window.Height,
            IsMaximized = window.IsMaximized,
        };
        return SaveAsync();
    }

    /// <summary>
    /// How large a kind of text is shown, in percent, or null for never chosen.
    /// The number as it was written: what it may be is the screens' business.
    /// </summary>
    public int? ZoomOf(string text) =>
        _settings.Zooms?.TryGetValue(text, out var percent) == true ? percent : null;

    /// <summary>Remembered by itself, so a file that cannot be read is left alone.</summary>
    public Task RememberZoomAsync(string text, int percent)
    {
        (_settings.Zooms ??= [])[text] = percent;
        return SaveUnlessUnreadableAsync();
    }

    /// <summary>
    /// Where a paper was left, or null when it was never opened here. Not in
    /// the diary: turning a page changes nothing in it (DESIGN §9).
    /// </summary>
    public ReadingPlace? PlaceIn(Guid paperId) =>
        _settings.ReadingPlaces?.GetValueOrDefault(paperId) is { } place
            ? new ReadingPlace(place.Page, place.Down, place.Zoom)
            : null;

    /// <summary>
    /// Remembers where a paper was left. The app does this by itself too, so
    /// it leaves a file that cannot be read alone.
    /// </summary>
    public Task RememberPlaceAsync(Guid paperId, ReadingPlace place)
    {
        ArgumentNullException.ThrowIfNull(place);

        if (CouldNotBeRead)
            return Task.CompletedTask;

        _settings.ReadingPlaces ??= [];
        _settings.ReadingPlaces[paperId] =
            new ReadingPlaceDto { Page = place.Page, Down = place.Down, Zoom = place.Zoom };
        return SaveAsync();
    }

    /// <summary>
    /// The old days "Look back" has shown, each with the day it was last shown
    /// on. Not in the diary: reading changes nothing in it (DESIGN §7).
    /// </summary>
    public IReadOnlyDictionary<DateOnly, DateOnly> ShownDays =>
        _settings.ShownDays ?? new Dictionary<DateOnly, DateOnly>();

    /// <summary>
    /// Replaces the days shown. The app does this by itself too, so it leaves
    /// a file that cannot be read alone.
    /// </summary>
    public Task RememberShownDaysAsync(IReadOnlyDictionary<DateOnly, DateOnly> shown)
    {
        ArgumentNullException.ThrowIfNull(shown);

        if (CouldNotBeRead)
            return Task.CompletedTask;

        // A copy: the caller's own goes on changing while this is saved.
        _settings.ShownDays = new Dictionary<DateOnly, DateOnly>(shown);
        return SaveAsync();
    }

    /// <summary>
    /// Whether the app has given quick capture its keys. It does so once: keys
    /// that were taken away stay away (DESIGN §9).
    /// </summary>
    public bool HasSetCaptureKeys => _settings.HasSetCaptureKeys == true;

    public Task RememberCaptureKeysWereSetAsync()
    {
        _settings.HasSetCaptureKeys = true;
        return SaveAsync();
    }

    /// <summary>
    /// Whether the user has said yes or no to having the app in the computer's
    /// app menu. It is offered once (DESIGN §10).
    /// </summary>
    public bool HasAnsweredAppMenuOffer => _settings.HasAnsweredAppMenuOffer == true;

    public Task RememberAppMenuOfferWasAnsweredAsync()
    {
        _settings.HasAnsweredAppMenuOffer = true;
        return SaveAsync();
    }

    /// <summary>
    /// The folder the user chose for the app's own file, or null for the
    /// standard one (DESIGN §10).
    /// </summary>
    public string? ProgramFolder => _settings.ProgramFolder;

    public Task SetProgramFolderAsync(string? folder)
    {
        _settings.ProgramFolder = folder;
        return SaveAsync();
    }

    /// <summary>
    /// The newest version that was in that folder, or has asked whether to go
    /// there, or null. Each version asks once (DESIGN §10).
    /// </summary>
    public string? VersionLastPlaced => _settings.VersionLastPlaced;

    public Task RememberVersionPlacedAsync(string version)
    {
        _settings.VersionLastPlaced = version;
        return SaveUnlessUnreadableAsync();
    }

    /// <summary>
    /// Whether the first start's question has had an answer. It is asked once
    /// (DESIGN §10).
    /// </summary>
    public bool HasBeenWelcomed => _settings.HasBeenWelcomed == true;

    public Task RememberWelcomeAsync()
    {
        _settings.HasBeenWelcomed = true;
        return SaveUnlessUnreadableAsync();
    }

    /// <summary>Whether a tip shows the first time something is opened.</summary>
    public bool ShowsTips => _settings.ShowsTips != false;

    public Task SetShowsTipsAsync(bool shows)
    {
        _settings.ShowsTips = shows;
        return SaveAsync();
    }

    public bool HasSeenTip(string tip) => _settings.SeenTips?.Contains(tip) == true;

    public Task RememberTipAsync(string tip)
    {
        (_settings.SeenTips ??= []).Add(tip);
        return SaveUnlessUnreadableAsync();
    }

    /// <summary>The step a chapter of the full guide was left at, from 0.</summary>
    public int GuideStepIn(string chapter) =>
        Math.Max(0, _settings.GuideSteps?.GetValueOrDefault(chapter) ?? 0);

    public bool HasFinishedChapter(string chapter) =>
        _settings.FinishedChapters?.Contains(chapter) == true;

    public Task RememberGuideStepAsync(string chapter, int step)
    {
        (_settings.GuideSteps ??= [])[chapter] = step;
        return SaveUnlessUnreadableAsync();
    }

    public Task RememberFinishedChapterAsync(string chapter)
    {
        _settings.GuideSteps?.Remove(chapter);
        (_settings.FinishedChapters ??= []).Add(chapter);
        return SaveUnlessUnreadableAsync();
    }

    // For what the app remembers by itself: known until it closes, but a file
    // that cannot be read is left alone (DESIGN §7).
    private Task SaveUnlessUnreadableAsync() => CouldNotBeRead ? Task.CompletedTask : SaveAsync();

    private async Task SaveAsync()
    {
        await _turn.WaitAsync();
        try
        {
            var temp = _path + DataLayout.TempFileSuffix;
            await DiskSteps.WriteAsync(temp, JsonSerializer.SerializeToUtf8Bytes(
                _settings, StudyDiaryJson.Context.SettingsDto));
            await DiskSteps.ReplaceAsync(temp, _path);

            CouldNotBeRead = false;
        }
        finally
        {
            _turn.Release();
        }
    }
}
