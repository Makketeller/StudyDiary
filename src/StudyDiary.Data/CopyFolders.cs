// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// The dated folders of copies inside a profile: <c>recovery/</c>, whose
/// older copies are pruned, and <c>damaged/</c> and <c>pre-upgrade/</c>, which
/// only grow (DESIGN §7).
/// </summary>
internal static class CopyFolders
{
    // DESIGN §7's number: a constant, not format, so changing it changes no
    // file.
    private const int DaysOfCopiesKept = 7;

    /// <summary>
    /// Both of the profile's files as they are now, byte for byte, into a new
    /// folder under <paramref name="folderName"/>, named for this moment
    /// (DESIGN §7). A missing file is left out. Returns the new folder.
    /// </summary>
    public static string CopyLiveFiles(
        string profileFolder, string folderName, TimeProvider clock)
    {
        var copyFolder = NewFolder(profileFolder, folderName, clock);

        string[] files =
            [DataLayout.HeaderPath(profileFolder), DataLayout.PayloadPath(profileFolder)];
        foreach (var file in files)
        {
            if (File.Exists(file))
                DiskSteps.Copy(file, Path.Combine(copyFolder, Path.GetFileName(file)));
        }

        return copyFolder;
    }

    /// <summary>
    /// The same for two files already read, such as an older version's, which
    /// may have come from a copy rather than from the profile.
    /// </summary>
    public static async Task KeepAsync(
        ProfileFiles files, string profileFolder, string folderName, TimeProvider clock)
    {
        var copyFolder = NewFolder(profileFolder, folderName, clock);

        await DiskSteps.WriteAsync(DataLayout.HeaderPath(copyFolder), files.Header);
        await DiskSteps.WriteAsync(DataLayout.PayloadPath(copyFolder), files.Payload);
    }

    /// <summary>
    /// The app's own copies in <c>recovery/</c>, oldest first; folders whose
    /// names are not ours are not among them (ARCHITECTURE).
    /// </summary>
    public static List<RecoveryCopy> RecoveryCopies(string profileFolder)
    {
        var recovery = Path.Combine(profileFolder, DataLayout.RecoveryFolderName);
        if (!Directory.Exists(recovery))
            return [];

        return Directory.GetDirectories(recovery)
            .Select(RecoveryCopy.FromFolder)
            .OfType<RecoveryCopy>()
            .OrderBy(copy => copy.Name)
            .ToList();
    }

    /// <summary>
    /// Keeps the newest copies and the first of each of the latest days that
    /// have one (ARCHITECTURE). Only folders whose names are ours are ever
    /// deleted.
    /// </summary>
    /// <param name="newestKept">
    /// How many of the newest, raised to <see cref="RecoveryDepth.Fewest"/>.
    /// </param>
    public static void PruneRecoveryCopies(string profileFolder, int newestKept)
    {
        var copies = RecoveryCopies(profileFolder);

        var newest = copies.TakeLast(RecoveryDepth.AtLeastTheFewest(newestKept));
        var firstOfEachDay = copies
            .GroupBy(copy => copy.TakenAt.Date)
            .TakeLast(DaysOfCopiesKept)
            .Select(day => day.First());

        var kept = newest.Concat(firstOfEachDay).ToHashSet();

        foreach (var copy in copies.Where(copy => !kept.Contains(copy)))
            DiskSteps.DeleteOutdated(copy.Folder);
    }

    private static string NewFolder(
        string profileFolder, string folderName, TimeProvider clock)
    {
        var parent = Path.Combine(profileFolder, folderName);
        var folder = Path.Combine(parent, DataLayout.NextName(parent, suffix: "", clock));

        DiskSteps.CreateFolder(folder);
        return folder;
    }
}
