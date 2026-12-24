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
    private string? _lastTryFailure;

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

    /// <summary>Where backups are kept, or null for nowhere.</summary>
    public string? Folder => _keeper.BackupFolder;

    /// <summary>True while they are on and nothing has gone wrong.</summary>
    public bool IsWell => IsOn && Problem is null;

    public bool HasProblem => Problem is not null;

    /// <summary>How backups are doing, in a few words.</summary>
    public string Headline =>
        !IsOn ? "Automatic backups are off"
        : _lastTryFailure is not null ? "The last backup didn't work"
        : HasProblem ? "The folder wasn't changed"
        : _newest is null ? "Automatic backups are on"
        : "Backups are working";

    /// <summary>
    /// What there is to know beside the headline, as statements. Never how
    /// long ago a backup was: that number only grows (DESIGN §5).
    /// </summary>
    public string Detail
    {
        get
        {
            var newest = _newest is { } takenAt
                ? $"The newest is from {TimeText.When(takenAt, _clock)}."
                : null;

            if (_lastTryFailure is not null)
                return newest is null ? _lastTryFailure : $"{_lastTryFailure} {newest}";

            return Problem
                ?? (!IsOn
                    ? "Choose a folder, and StudyDiary keeps backups there by itself."
                    : newest ?? "There is no backup of this diary yet.");
        }
    }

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
        _lastTryFailure = null;
        if (!IsOn)
        {
            Problem = _keeper.SettingsAreUnreadable
                ? "StudyDiary's settings can't be read, so automatic backups are off. "
                  + "Choose the folder again to turn them on. Your diary is not affected."
                : null;
            AnnounceStatus();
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
            _lastTryFailure = $"{e.Message} Your diary itself is saved as usual.";
            Problem = $"The automatic backup didn't work. {_lastTryFailure}";
        }

        AnnounceStatus();
    }

    private void AnnounceStatus()
    {
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(IsWell));
        OnPropertyChanged(nameof(HasProblem));
        OnPropertyChanged(nameof(Folder));
        OnPropertyChanged(nameof(Headline));
        OnPropertyChanged(nameof(Detail));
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
            _lastTryFailure = null;
            Problem = $"The folder couldn't be remembered. {e.Message}";
            AnnounceStatus();
            return;
        }

        _newest = null;
        await RunAsync();
    }
}
