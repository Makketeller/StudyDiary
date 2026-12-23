// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// The papers beside a diary's automatic backups, each copied there once
/// instead of into every zip (DESIGN §7). Nothing here deletes one.
/// </summary>
/// <remarks>
/// The app never changes a PDF, but the program it is read in may, by saving
/// marks into it. That copy is kept as well, as <c>a3f2c9d1b07e_2.pdf</c>, and
/// the last one is what a restore takes.
/// </remarks>
internal static class PaperCopies
{
    /// <summary>
    /// Copies every paper that is not in the folder of backups yet, or not as
    /// it is now, which its size tells.
    /// </summary>
    public static async Task KeepAsync(string profileFolder, string backupsFolder)
    {
        var papers = new DirectoryInfo(Path.Combine(profileFolder, DataLayout.PapersFolderName));
        if (!papers.Exists)
            return;

        var copies = Path.Combine(backupsFolder, DataLayout.PapersFolderName);
        foreach (var paper in papers.EnumerateFiles().Where(file => PaperFolder.IsName(file.Name)))
        {
            var newest = NewestOf(copies, paper.Name);
            if (newest?.Length == paper.Length)
                continue;

            DiskSteps.CreateFolder(copies);
            await CopyAsync(paper.FullName, newest is null
                ? Path.Combine(copies, paper.Name)
                : Path.Combine(copies, Numbered(paper.Name, NumberOf(newest.Name) + 1)));
        }
    }

    /// <summary>
    /// Adds the papers with these names to the profile, from the folder beside
    /// a backup. One already there is left as it is. One that is not to be had
    /// is passed over: the entries written from it matter more (DESIGN §7).
    /// </summary>
    public static async Task AddToAsync(string profileFolder, string backupFile, IEnumerable<string> names)
    {
        var copies = Path.Combine(Path.GetDirectoryName(backupFile)!, DataLayout.PapersFolderName);
        var papers = Path.Combine(profileFolder, DataLayout.PapersFolderName);

        foreach (var name in names)
        {
            var target = Path.Combine(papers, name);
            try
            {
                if (File.Exists(target) || NewestOf(copies, name) is not { } copy)
                    continue;

                DiskSteps.CreateFolder(papers);
                await CopyAsync(copy.FullName, target);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    // Under its own name only once it is whole and the same.
    private static async Task CopyAsync(string from, string to)
    {
        var temp = to + DataLayout.TempFileSuffix;
        try
        {
            await using (var source = File.OpenRead(from))
                await DiskSteps.WriteAsync(temp, file => source.CopyToAsync(file));

            await using (var written = File.OpenRead(temp))
            await using (var original = File.OpenRead(from))
            {
                if (!await BackupFile.AreSameAsync(written, original))
                    throw new IOException($"{Path.GetFileName(from)} is not the same after copying it.");
            }

            await DiskSteps.ReplaceAsync(temp, to);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            DiskSteps.DeleteOutdated(temp);
            throw;
        }
    }

    private static FileInfo? NewestOf(string folder, string name)
    {
        FileInfo? newest = null;
        for (var number = 1; ; number++)
        {
            var file = new FileInfo(Path.Combine(folder, Numbered(name, number)));
            if (!file.Exists)
                return newest;

            newest = file;
        }
    }

    private static string Numbered(string name, int number) =>
        number == 1 ? name : $"{Path.GetFileNameWithoutExtension(name)}_{number}{Path.GetExtension(name)}";

    private static int NumberOf(string name) =>
        Path.GetFileNameWithoutExtension(name).Split('_') is [_, var number] ? int.Parse(number) : 1;
}
