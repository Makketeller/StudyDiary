// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Automatic backups as the user meets them (DESIGN §7): the folder, the
/// newest backup, and what went wrong with the last try. One is shared by
/// the diary, which shows only a problem, and the "Your data" screen.
/// </summary>
public sealed class AutomaticBackupViewModel : ViewModelBase
{
    private readonly IDiaryKeeper _keeper;
    private readonly IFilePicker _files;
    private readonly TimeProvider _clock;

    private DateTime? _newest;
    private string? _problem;

    public AutomaticBackupViewModel(IDiaryKeeper keeper, IFilePicker files, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(clock);

        _keeper = keeper;
        _files = files;
        _clock = clock;
    }

    public bool IsOn => _keeper.BackupFolder is not null;

    /// <summary>
    /// Where backups are kept and when the newest was taken, as statements.
    /// Never how long ago: that number only grows (DESIGN §5).
    /// </summary>
    public string Status => _keeper.BackupFolder is not { } folder
        ? "Off. Choose a folder, and StudyDiary keeps backups of your diary there by itself."
        : _newest is { } newest
            ? $"Backups are kept in {folder}. The newest is from {TimeText.When(newest, _clock)}."
            : $"Backups are kept in {folder}. There is none of this diary yet.";

    /// <summary>
    /// What went wrong, in whole sentences, or null while all is well.
    /// </summary>
    public string? Problem
    {
        get => _problem;
        private set => SetField(ref _problem, value);
    }

    /// <summary>
    /// Backs up if the diary has changed. When it opens, when it closes, and
    /// after a folder is chosen.
    /// </summary>
    public async Task RunAsync()
    {
        if (!IsOn)
        {
            Problem = _keeper.SettingsAreUnreadable
                ? "StudyDiary's settings can't be read, so automatic backups are off. "
                  + "Choose the folder again to turn them on. Your diary is not affected."
                : null;
            return;
        }

        try
        {
            await _keeper.BackUpAutomaticallyAsync();
            _newest = await _keeper.FindNewestBackupAsync();
            Problem = null;
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = $"The automatic backup didn't work. {e.Message} "
                + "Your diary itself is saved as usual.";
        }

        OnPropertyChanged(nameof(Status));
    }

    /// <summary>
    /// The same, unless today already has a backup: for an app left open for
    /// days. Called now and then while it runs.
    /// </summary>
    public async Task RunOnceADayAsync()
    {
        if (Problem is null && _newest?.Date == _clock.GetLocalNow().Date)
            return;

        await RunAsync();
    }

    // Bound to Try again: it only awaits (ARCHITECTURE).
    public async void TryAgain() => await RunAsync();

    public async Task ChooseFolderAsync()
    {
        if (await _files.ChooseFolderAsync("Choose a folder for automatic backups") is { } folder)
            await SetFolderAsync(folder);
    }

    /// <summary>Stops making backups. Those already made stay.</summary>
    public Task TurnOffAsync() => SetFolderAsync(null);

    private async Task SetFolderAsync(string? folder)
    {
        try
        {
            await _keeper.SetBackupFolderAsync(folder);
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            Problem = $"The folder couldn't be remembered. {e.Message}";
            return;
        }

        _newest = null;
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(Status));
        await RunAsync();
    }
}
