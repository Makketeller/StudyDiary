// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.IO.Compression;
using System.Text.Json;

namespace StudyDiary.Data;

/// <summary>
/// A backup: one zip file holding a profile's folder under
/// <c>profiles/</c>, as it sits in the data folder (DESIGN §7).
/// </summary>
public sealed record BackupFile : DiaryCopy
{
    // Zip entry names use / on every system, whatever the disk uses.
    private const char Separator = '/';

    // One fixed name, so what a crash leaves behind is written over by the
    // next backup rather than piling up.
    private const string UnfinishedFileName = "studydiary-unfinished" + DataLayout.TempFileSuffix;

    private const int PieceLength = 81920;

    private BackupFile(string file, DateTime takenAt, TimestampedName? name) : base(takenAt)
    {
        FilePath = file;
        Name = name;
    }

    public string FilePath { get; }

    // Null for a file the user named.
    internal TimestampedName? Name { get; }

    /// <summary>
    /// The file the user pointed at. Not yet checked: it may turn out not to
    /// be a backup at all.
    /// </summary>
    public static BackupFile At(string file) =>
        Named(file) ?? new BackupFile(file, File.GetLastWriteTime(file), name: null);

    // The app's own backups in a folder, oldest first. Files whose names are
    // not ours are not among them.
    internal static IReadOnlyList<BackupFile> In(string folder) =>
        Directory.Exists(folder)
            ? Directory.GetFiles(folder)
                .Select(Named)
                .OfType<BackupFile>()
                .OrderBy(backup => backup.Name)
                .ToList()
            : [];

    /// <summary>
    /// Writes the profile's folder to a new backup, checks it as a profile is
    /// checked when it opens, and only then gives it its name.
    /// </summary>
    /// <param name="withPapers">
    /// False for one that has the papers beside it (DESIGN §7).
    /// </param>
    internal static async Task WriteAsync(
        string file, string profileFolder, TimeProvider clock, bool withPapers = true)
    {
        // Each backup there would hold every one before it, and all of them
        // would be lost together with the diary.
        if (Path.GetFullPath(file).StartsWith(
            Path.GetFullPath(profileFolder) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase))
            throw new IOException(
                "That folder is inside the diary's own, so a backup there would be lost "
                + "together with the diary. Choose another folder.");

        ProfileFiles files;
        try
        {
            files = await ProfileFiles.ReadAsync(profileFolder);
            _ = JsonEntryStore.Check(files);
        }
        catch (RefusedFileException e)
        {
            // Broken by something else while the diary is open. Not a bug, so
            // it is reported like a missing folder.
            throw new IOException(
                "The diary's files were changed outside Inse and can't be read.", e);
        }

        await WriteUncheckedAsync(file, profileFolder, clock, checkAgainst: files, withPapers);
    }

    /// <summary>
    /// Keeps what a restore is about to replace. Not checked, because it may
    /// be a damaged diary, and it is kept all the same. Without the papers: a
    /// restore deletes none (DESIGN §7).
    /// </summary>
    internal static async Task KeepBeforeRestoreAsync(string profileFolder, TimeProvider clock)
    {
        var folder = DataLayout.PreRestoreFolder(profileFolder);
        DiskSteps.CreateFolder(folder);

        var name = DataLayout.NextName(folder, DataLayout.BackupFileSuffix, clock);
        await WriteUncheckedAsync(
            Path.Combine(folder, name), profileFolder, clock, checkAgainst: null, withPapers: false);
    }

    internal override Task<ProfileFiles> ReadFilesAsync() => ReadFilesAsync(FilePath);

    /// <summary>
    /// Adds the backup's other files to the profile: <c>attachments/</c>,
    /// <c>papers/</c>, <c>damaged/</c> and <c>pre-upgrade/</c> today. One already there is left
    /// as it is: these folders only ever grow (DESIGN §7).
    /// </summary>
    /// <param name="isWanted">
    /// Asked about each file by its name inside the profile. Null for all.
    /// </param>
    internal async Task AddOtherFilesToAsync(string profileFolder, Func<string, bool>? isWanted = null)
    {
        using var zip = ZipFile.OpenRead(FilePath);
        var prefix = ProfilePrefix(zip, FilePath);
        var root = Path.GetFullPath(profileFolder) + Path.DirectorySeparatorChar;

        foreach (var entry in zip.Entries.Where(entry =>
            entry.FullName.StartsWith(prefix, StringComparison.Ordinal)
            && !entry.FullName.EndsWith(Separator)))
        {
            var relative = entry.FullName[prefix.Length..];
            if (!BelongsInABackup(relative)
                || relative is DataLayout.HeaderFileName or DataLayout.PayloadFileName
                || isWanted?.Invoke(relative) == false)
                continue;

            // A name such as ../../file would land outside the profile. No
            // backup of ours holds one.
            var target = Path.GetFullPath(Path.Combine(profileFolder, relative));
            if (!target.StartsWith(root, StringComparison.Ordinal) || File.Exists(target))
                continue;

            DiskSteps.CreateFolder(Path.GetDirectoryName(target)!);

            // Through a temporary file, so a crash cannot leave half a file
            // that the next try would take for a whole one.
            var temp = target + DataLayout.TempFileSuffix;
            await DiskSteps.WriteAsync(temp, async file =>
            {
                await using var content = await entry.OpenAsync();
                await content.CopyToAsync(file);
            });
            await DiskSteps.ReplaceAsync(temp, target);
        }
    }

    /// <summary>
    /// Whether every attachment in the profile is in this backup too. By name
    /// and size, since the app never changes one. One that is only in the
    /// backup does not count: a file lost here is no reason for a new backup.
    /// </summary>
    internal bool HoldsAttachmentsOf(string profileFolder)
    {
        var folder = new DirectoryInfo(Path.Combine(profileFolder, DataLayout.AttachmentsFolderName));
        if (!folder.Exists)
            return true;

        using var zip = ZipFile.OpenRead(FilePath);
        var prefix = ProfilePrefix(zip, FilePath);

        return folder.EnumerateFiles()
            .Select(file => (Name: DataLayout.AttachmentInBackup(file.Name), file.Length))
            .Where(file => BelongsInABackup(file.Name))
            .All(file => zip.GetEntry(prefix + file.Name)?.Length == file.Length);
    }

    private static BackupFile? Named(string file) =>
        TimestampedName.Read(Path.GetFileName(file), DataLayout.BackupFileSuffix) is { } name
            ? new BackupFile(file, name.Time, name)
            : null;

    private static async Task WriteUncheckedAsync(
        string file, string profileFolder, TimeProvider clock, ProfileFiles? checkAgainst, bool withPapers)
    {
        // In the same folder, so the rename stays on one disk (ARCHITECTURE).
        var temp = Path.Combine(Path.GetDirectoryName(file)!, UnfinishedFileName);

        try
        {
            await DiskSteps.WriteAsync(temp, stream => FillAsync(stream, profileFolder, clock, withPapers));

            if (checkAgainst is not null)
            {
                await RequireSameFilesAsync(temp, checkAgainst);
                await RequireSameOtherFilesAsync(temp, profileFolder);
            }

            await DiskSteps.ReplaceAsync(temp, file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A full disk is not made fuller by what could not be finished.
            DiskSteps.DeleteOutdated(temp);
            throw;
        }
    }

    private static async Task FillAsync(
        Stream stream, string profileFolder, TimeProvider clock, bool withPapers)
    {
        await using var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
        var prefix = $"{DataLayout.ProfilesFolderName}/{Path.GetFileName(profileFolder)}/";

        foreach (var path in Directory
            .EnumerateFiles(profileFolder, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(profileFolder, path)
                .Replace(Path.DirectorySeparatorChar, Separator);
            if (!BelongsInABackup(relative) || (!withPapers && IsIn(DataLayout.PapersFolderName, relative)))
                continue;

            // Images and papers are compressed already, and trying again takes long.
            var entry = zip.CreateEntry(prefix + relative, IsImageOrPaper(relative)
                ? CompressionLevel.NoCompression
                : CompressionLevel.Optimal);
            entry.LastWriteTime = clock.GetLocalNow();

            await using var content = await entry.OpenAsync();
            await using var source = File.OpenRead(path);
            await source.CopyToAsync(content);
        }
    }

    // The bytes that come back out must be the bytes that passed the check.
    private static async Task RequireSameFilesAsync(string file, ProfileFiles expected)
    {
        try
        {
            var written = await ReadFilesAsync(file);
            if (written.Header.AsSpan().SequenceEqual(expected.Header)
                && written.Payload.AsSpan().SequenceEqual(expected.Payload))
                return;
        }
        catch (RefusedFileException e)
        {
            throw new IOException("The backup could not be read back after writing it.", e);
        }

        throw new IOException("The backup is not the same as the diary after writing it.");
    }

    // Compared piece by piece: all the images and papers together can be large.
    private static async Task RequireSameOtherFilesAsync(string file, string profileFolder)
    {
        try
        {
            using var zip = ZipFile.OpenRead(file);
            var prefix = ProfilePrefix(zip, file);

            foreach (var entry in zip.Entries)
            {
                var relative = entry.FullName[prefix.Length..];
                if (!IsImageOrPaper(relative))
                    continue;

                await using var written = await entry.OpenAsync();
                await using var original = File.OpenRead(Path.Combine(profileFolder, relative));
                if (!await AreSameAsync(written, original))
                    throw new IOException($"{relative} is not the same in the backup after writing it.");
            }
        }
        catch (InvalidDataException e)
        {
            throw new IOException("The backup could not be read back after writing it.", e);
        }
    }

    internal static async Task<bool> AreSameAsync(Stream one, Stream other)
    {
        var (first, second) = (new byte[PieceLength], new byte[PieceLength]);

        while (true)
        {
            var length = await one.ReadAtLeastAsync(first, PieceLength, throwOnEndOfStream: false);
            var otherLength = await other.ReadAtLeastAsync(second, PieceLength, throwOnEndOfStream: false);

            if (!first.AsSpan(0, length).SequenceEqual(second.AsSpan(0, otherLength)))
                return false;
            if (length < PieceLength)
                return true;
        }
    }

    private static async Task<ProfileFiles> ReadFilesAsync(string file)
    {
        try
        {
            using var zip = ZipFile.OpenRead(file);
            var prefix = ProfilePrefix(zip, file);

            return new ProfileFiles(
                await ReadEntryAsync(zip, prefix + DataLayout.HeaderFileName),
                await ReadEntryAsync(zip, prefix + DataLayout.PayloadFileName));
        }
        // What the zip reader throws for a file that is not a zip.
        catch (InvalidDataException e)
        {
            throw NotABackup(file, e);
        }
    }

    private static async Task<byte[]> ReadEntryAsync(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name)
            ?? throw ProfileFiles.Missing(name[(name.LastIndexOf(Separator) + 1)..]);

        await using var content = await entry.OpenAsync();
        using var bytes = new MemoryStream();
        await content.CopyToAsync(bytes);

        // .NET 10 leaves this check to whoever reads the zip.
        var read = bytes.ToArray();
        return Crc32.Of(read) == entry.Crc32
            ? read
            : throw Damaged(name[(name.LastIndexOf(Separator) + 1)..]);
    }

    // The one profile folder in the zip, such as "profiles/default/".
    private static string ProfilePrefix(ZipArchive zip, string file)
    {
        var prefixes = zip.Entries
            .Select(entry => entry.FullName.Split(Separator))
            .Where(parts => parts.Length > 2 && parts[0] == DataLayout.ProfilesFolderName)
            .Select(parts => $"{parts[0]}/{parts[1]}/")
            .Distinct()
            .ToList();

        return prefixes.Count == 1 ? prefixes[0] : throw NotABackup(file);
    }

    private static RefusedFileException NotABackup(string file, Exception? inner = null) =>
        new(file, new JsonException(
            $"{Path.GetFileName(file)} is not an Inse backup.",
            path: null, lineNumber: null, bytePositionInLine: null, inner));

    private static RefusedFileException Damaged(string name) =>
        new(name, new JsonException(
            $"{name} in this backup is damaged.",
            path: null, lineNumber: null, bytePositionInLine: null));

    private static bool IsImageOrPaper(string relative) =>
        IsIn(DataLayout.AttachmentsFolderName, relative) || IsIn(DataLayout.PapersFolderName, relative);

    private static bool IsIn(string folder, string relative) =>
        relative.StartsWith(folder + Separator, StringComparison.Ordinal);

    // Everything in the profile's folder, whatever a later version adds,
    // except what DESIGN §7 names.
    private static bool BelongsInABackup(string relative) =>
        relative != DataLayout.LockFileName
        && !IsIn(DataLayout.RecoveryFolderName, relative)
        && !IsIn(DataLayout.CapturedFolderName, relative)
        && !relative.EndsWith(DataLayout.TempFileSuffix, StringComparison.Ordinal);
}
