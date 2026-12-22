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

    public async Task SetAutomaticBackupFolderAsync(string? folder)
    {
        _settings.AutomaticBackupFolder =
            folder is null ? null : AutomaticBackups.FolderMeantBy(folder);

        var temp = _path + DataLayout.TempFileSuffix;
        await DiskSteps.WriteAsync(temp, JsonSerializer.SerializeToUtf8Bytes(
            _settings, StudyDiaryJson.Context.SettingsDto));
        await DiskSteps.ReplaceAsync(temp, _path);

        CouldNotBeRead = false;
    }
}
