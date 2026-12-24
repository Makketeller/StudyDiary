// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;

namespace StudyDiary.Data;

/// <summary>
/// Every folder and file name under the machine's data folder, in one
/// place (ARCHITECTURE). All lowercase, and never renamed once released:
/// renaming one means moving every user's diary.
/// </summary>
public static class DataLayout
{
    internal const string AppFolderName = "studydiary";
    internal const string DevelopmentAppFolderName = "studydiary-dev";
    internal const string ProfilesFolderName = "profiles";
    internal const string DefaultProfileFolderName = "default";
    internal const string HeaderFileName = "profile.json";
    internal const string PayloadFileName = "payload.json";
    internal const string TempFileSuffix = ".tmp";
    internal const string DamagedFolderName = "damaged";
    internal const string RecoveryFolderName = "recovery";
    internal const string PreUpgradeFolderName = "pre-upgrade";
    internal const string PreRestoreFolderName = "pre-restore";
    internal const string AttachmentsFolderName = "attachments";
    internal const string PapersFolderName = "papers";
    internal const string PaperTextFolderName = "paper-text";
    internal const string CapturedFolderName = "captured";
    internal const string LockFileName = "lock";
    internal const string SettingsFileName = "settings.json";
    internal const string BackupsFolderName = "Fledge backups";
    internal const string FormerBackupsFolderName = "StudyDiary backups";
    internal const string BackupFileSuffix = ".zip";

    // Folders named for a moment: sorts in time order as plain text, and no
    // colons, which Windows forbids in a name (DESIGN §7). The offset from
    // UTC follows it, added by TimestampNow: .NET's own form has a colon.
    internal const string TimestampFormat = "yyyy-MM-dd_HH-mm-ss";
    private const string OffsetFormat = "hhmm";

    /// <summary>
    /// The default profile's folder, under the folder App resolved from
    /// <see cref="Environment.SpecialFolder.LocalApplicationData"/>.
    /// </summary>
    public static string DefaultProfileFolder(string localAppData) =>
        Path.Combine(
            localAppData,
            AppFolderName,
            ProfilesFolderName,
            DefaultProfileFolderName);

    /// <summary>
    /// The default profile's folder for a Debug build: beside the real one,
    /// never inside it, so development cannot open the diary in daily use
    /// (ARCHITECTURE).
    /// </summary>
    public static string DevelopmentProfileFolder(string localAppData) =>
        Path.Combine(
            localAppData,
            DevelopmentAppFolderName,
            ProfilesFolderName,
            DefaultProfileFolderName);

    internal static string HeaderPath(string folder) => Path.Combine(folder, HeaderFileName);

    internal static string PayloadPath(string folder) => Path.Combine(folder, PayloadFileName);

    // Relative to the profile's folder. A zip has / in names on every system.
    internal static string AttachmentInBackup(string name) => $"{AttachmentsFolderName}/{name}";

    internal static string PaperInBackup(string name) => $"{PapersFolderName}/{name}";

    // Beside the profiles, one folder per profile, so a restore never
    // replaces the folder its own safety copy is in (DESIGN §7).
    internal static string PreRestoreFolder(string profileFolder) =>
        Path.Combine(
            Path.GetDirectoryName(profileFolder)!,
            PreRestoreFolderName,
            Path.GetFileName(profileFolder));

    // Beside the profiles folder: it belongs to the computer, not to a
    // diary (DESIGN §7).
    internal static string SettingsPath(string profileFolder) =>
        Path.Combine(
            Path.GetDirectoryName(Path.GetDirectoryName(profileFolder)!)!,
            SettingsFileName);

    // Beside the profiles, one folder per profile: it can be made again, so it
    // belongs in no backup (DESIGN §9).
    internal static string PaperTextFolder(string profileFolder) =>
        Path.Combine(
            Path.GetDirectoryName(Path.GetDirectoryName(profileFolder)!)!,
            PaperTextFolderName,
            Path.GetFileName(profileFolder));

    // This moment as a name: 2026-10-08_14-30-12+0200.
    internal static string TimestampNow(TimeProvider clock)
    {
        var now = clock.GetLocalNow();
        var sign = now.Offset < TimeSpan.Zero ? '-' : '+';

        return now.ToString(TimestampFormat, CultureInfo.InvariantCulture)
            + sign + now.Offset.ToString(OffsetFormat, CultureInfo.InvariantCulture);
    }

    // The name for something new made in parent now. Several in one second
    // get _2, _3: one past the highest that second already has, never a gap
    // left by pruning, because a reused lower number would sort the newest
    // among the oldest (ARCHITECTURE).
    internal static string NextName(string parent, string suffix, TimeProvider clock)
    {
        var stamp = TimestampNow(clock);

        var highest = Directory.Exists(parent)
            ? Directory.GetFileSystemEntries(parent)
                .Select(path => Path.GetFileName(path))
                .Where(name => name.StartsWith(stamp, StringComparison.Ordinal))
                .Select(name => TimestampedName.Read(name, suffix)?.Counter ?? 0)
                .DefaultIfEmpty(0)
                .Max()
            : 0;

        return (highest == 0 ? stamp : $"{stamp}_{highest + 1}") + suffix;
    }
}
