// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// The backups the app keeps by itself in a folder the user chose. It writes
/// and deletes only inside a folder it makes there, one folder per diary,
/// and only files with a name it gave (DESIGN §7).
/// </summary>
internal static class AutomaticBackups
{
    // DESIGN §7's numbers: constants, not format.
    private const int NewestBackupsKept = 10;
    private const int MonthsOfBackupsKept = 12;

    // Enough of the profile's id to tell two diaries apart in a folder name.
    private const int IdLength = 8;

    /// <summary>
    /// Every automatic backup in the folder, whichever diary it is of, oldest
    /// first: after a lost disk, the new diary has no backups of its own.
    /// </summary>
    public static IReadOnlyList<BackupFile> AllIn(string chosenFolder)
    {
        var ours = OursIn(chosenFolder);

        return Directory.Exists(ours)
            ? Directory.GetDirectories(ours)
                .SelectMany(BackupFile.In)
                .OrderBy(backup => backup.Name)
                .ToList()
            : [];
    }

    /// <summary>
    /// The folder meant by one the user chose: someone looking for their old
    /// backups points at the folder the app made, or at the one inside it.
    /// </summary>
    public static string FolderMeantBy(string chosenFolder)
    {
        for (var folder = new DirectoryInfo(chosenFolder); folder is not null; folder = folder.Parent)
        {
            if (folder.Name is DataLayout.BackupsFolderName or DataLayout.FormerBackupsFolderName
                && folder.Parent is not null)
                return folder.Parent.FullName;
        }

        return chosenFolder;
    }

    internal static IReadOnlyList<BackupFile> OfDiary(
        string chosenFolder, string profileFolder, Guid profileId) =>
        BackupFile.In(FolderOfDiary(chosenFolder, profileFolder, profileId));

    /// <exception cref="DirectoryNotFoundException">
    /// The chosen folder is missing. It is never created: for a stick that is
    /// not plugged in, that would put the backups on the disk they are meant
    /// to outlive.
    /// </exception>
    internal static async Task BackUpIfChangedAsync(
        string chosenFolder, string profileFolder, Guid profileId, TimeProvider clock)
    {
        if (!Directory.Exists(chosenFolder))
            throw new DirectoryNotFoundException($"The folder {chosenFolder} can't be found.");

        var folder = FolderOfDiary(chosenFolder, profileFolder, profileId);

        // Papers first, so a backup never waits for the papers it names.
        await PaperCopies.KeepAsync(profileFolder, folder);
        if (await IsUpToDateAsync(BackupFile.In(folder).LastOrDefault(), profileFolder))
            return;

        DiskSteps.CreateFolder(folder);
        var name = DataLayout.NextName(folder, DataLayout.BackupFileSuffix, clock);
        await BackupFile.WriteAsync(
            Path.Combine(folder, name), profileFolder, clock, withPapers: false);

        Prune(folder);
    }

    // The files decide, not a note of when the last backup ran, so whatever
    // went wrong with it is made good by the next one (DESIGN §7).
    private static async Task<bool> IsUpToDateAsync(BackupFile? newest, string profileFolder)
    {
        if (newest is null)
            return false;

        try
        {
            var backedUp = await newest.ReadFilesAsync();
            var now = await ProfileFiles.ReadAsync(profileFolder);

            return backedUp.Header.AsSpan().SequenceEqual(now.Header)
                && backedUp.Payload.AsSpan().SequenceEqual(now.Payload)
                && newest.HoldsAttachmentsOf(profileFolder);
        }
        catch (RefusedFileException)
        {
            return false;
        }
    }

    // Keeps the newest and the first of each of the latest months that have
    // one, like recovery copies with months for days.
    private static void Prune(string folder)
    {
        var backups = BackupFile.In(folder);

        var newest = backups.TakeLast(NewestBackupsKept);
        var firstOfEachMonth = backups
            .GroupBy(backup => (backup.TakenAt.Year, backup.TakenAt.Month))
            .TakeLast(MonthsOfBackupsKept)
            .Select(month => month.First());

        var kept = newest.Concat(firstOfEachMonth).ToHashSet();

        foreach (var backup in backups.Where(backup => !kept.Contains(backup)))
            DiskSteps.DeleteOutdated(backup.FilePath);
    }

    // Backups begun before the app was called Fledge go on where they are: in
    // two folders, the older ones would look lost.
    private static string OursIn(string chosenFolder)
    {
        var former = Path.Combine(chosenFolder, DataLayout.FormerBackupsFolderName);

        return Directory.Exists(former)
            ? former
            : Path.Combine(chosenFolder, DataLayout.BackupsFolderName);
    }

    private static string FolderOfDiary(
        string chosenFolder, string profileFolder, Guid profileId) =>
        Path.Combine(
            OursIn(chosenFolder),
            $"{Path.GetFileName(profileFolder)}-{profileId.ToString("N")[..IdLength]}");
}
