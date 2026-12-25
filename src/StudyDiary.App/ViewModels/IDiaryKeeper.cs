// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Everything that keeps an open diary safe and moves it in and out, as the
/// "Your data" screen sees it (DESIGN §7).
/// </summary>
public interface IDiaryKeeper : ICopyKeeper
{
    string DiaryName { get; }

    /// <summary>The profile's folder, holding everything of this diary.</summary>
    string DiaryFolder { get; }

    /// <summary>The folder for automatic backups, or null for none.</summary>
    string? BackupFolder { get; }

    /// <summary>
    /// True when the settings file cannot be read, so the folder chosen
    /// earlier is not known.
    /// </summary>
    bool SettingsAreUnreadable { get; }

    Task SetBackupFolderAsync(string? folder);

    /// <summary>
    /// How many of its newest own copies the app keeps, or null while the
    /// settings are unreadable and all of them stay.
    /// </summary>
    int? OwnCopiesKept { get; }

    /// <summary>Holds from the next save on (DESIGN §7).</summary>
    Task SetOwnCopiesKeptAsync(int copies);

    /// <summary>
    /// Keeps a backup in the chosen folder, if the diary has changed.
    /// </summary>
    Task BackUpAutomaticallyAsync();

    /// <summary>
    /// When this diary's newest automatic backup was taken, or null.
    /// </summary>
    Task<DateTime?> FindNewestBackupAsync();

    Task BackUpAsync(string file);

    /// <summary>
    /// Writes the readable export into a new folder and returns it.
    /// </summary>
    /// <param name="only">The ids to write, or null for every entry.</param>
    Task<string> ExportAsync(string folder, IReadOnlySet<Guid>? only = null);

    /// <summary>
    /// Writes the daily log as text files into a new folder and returns it.
    /// </summary>
    Task<string> ExportLogAsync(string folder);

    /// <summary>The entries a copy holds and the diary no longer does.</summary>
    Task<IReadOnlyList<LostEntryOffer>> FindLostEntriesAsync(DiaryCopy copy);

    /// <summary>The folders the app never deletes from, with their sizes.</summary>
    Task<IReadOnlyList<KeptFolder>> MeasureKeptFoldersAsync();
}
