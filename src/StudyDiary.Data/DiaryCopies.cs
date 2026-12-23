// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// The copies of a diary the app knows where to find, by where they are
/// kept, each list oldest first. Listed by name and not yet checked.
/// </summary>
public static class DiaryCopies
{
    /// <summary>The app's own recovery copies.</summary>
    public static IReadOnlyList<DiaryCopy> Recovery(string profileFolder) =>
        CopyFolders.RecoveryCopies(profileFolder);

    /// <summary>What earlier restores replaced.</summary>
    public static IReadOnlyList<DiaryCopy> BeforeRestores(string profileFolder) =>
        BackupFile.In(DataLayout.PreRestoreFolder(profileFolder));

    /// <summary>
    /// Every automatic backup in the folder the user chose, whichever diary
    /// it is of: after a lost disk, the new diary has none of its own.
    /// </summary>
    public static IReadOnlyList<DiaryCopy> AutomaticBackups(string chosenFolder) =>
        Data.AutomaticBackups.AllIn(chosenFolder);

    /// <summary>
    /// The folders the app never deletes from, and how much each holds, so
    /// the user can clean up by hand (DESIGN §7). Those not there are empty.
    /// </summary>
    public static IReadOnlyList<(Archive Archive, string Folder, long Bytes)> KeptForever(
        string profileFolder) =>
        [
            Measure(Archive.Attachments,
                Path.Combine(profileFolder, DataLayout.AttachmentsFolderName)),
            Measure(Archive.Papers,
                Path.Combine(profileFolder, DataLayout.PapersFolderName)),
            Measure(Archive.Damaged,
                Path.Combine(profileFolder, DataLayout.DamagedFolderName)),
            Measure(Archive.PreUpgrade,
                Path.Combine(profileFolder, DataLayout.PreUpgradeFolderName)),
            Measure(Archive.PreRestore, DataLayout.PreRestoreFolder(profileFolder)),
        ];

    private static (Archive, string, long) Measure(Archive archive, string folder) =>
        (archive, folder, Directory.Exists(folder)
            ? new DirectoryInfo(folder)
                .EnumerateFiles("*", SearchOption.AllDirectories)
                .Sum(file => file.Length)
            : 0);
}
