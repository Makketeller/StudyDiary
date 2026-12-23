// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Text.Json;
using StudyDiary.Domain.Entries;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.Data;

/// <summary>
/// The <c>captured/</c> folder of one profile: a file for each thought that the
/// diary has not taken in yet. Quick capture writes it from a process of its
/// own, and every file appears whole or not at all, so neither side needs a
/// lock (ARCHITECTURE).
/// </summary>
public sealed class CapturedFolder(string profileFolder) : ICaptures
{
    private const string Suffix = ".json";
    private const string UnfinishedFileName = "unfinished.txt";

    private readonly string _folder = Path.Combine(profileFolder, DataLayout.CapturedFolderName);

    public IAttachments Attachments { get; } = new AttachmentFolder(profileFolder);

    private string UnfinishedPath => Path.Combine(_folder, UnfinishedFileName);

    public Task KeepAsync(Entry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return WriteAsync(
            Path.Combine(_folder, entry.Id + Suffix),
            JsonSerializer.SerializeToUtf8Bytes(
                new CapturedDto
                {
                    Id = entry.Id,
                    Body = entry.Body,
                    CreatedOn = entry.CreatedOn,
                    CreatedAt = entry.CreatedAt,
                },
                StudyDiaryJson.Context.CapturedDto));
    }

    public async Task KeepUnfinishedAsync(string words)
    {
        ArgumentNullException.ThrowIfNull(words);

        var earlier = File.Exists(UnfinishedPath) ? await File.ReadAllTextAsync(UnfinishedPath) : "";
        var all = earlier.Length == 0 ? words : $"{earlier}\n\n{words}";
        await WriteAsync(UnfinishedPath, System.Text.Encoding.UTF8.GetBytes(all));
    }

    public async Task<string> TakeUnfinishedAsync()
    {
        if (!File.Exists(UnfinishedPath))
            return "";

        var words = await File.ReadAllTextAsync(UnfinishedPath);
        DiskSteps.DeleteOutdated(UnfinishedPath);
        return words;
    }

    /// <summary>
    /// Every thought waiting, oldest first, each with its file, and the files
    /// that hold none. One that another program holds just now is left out,
    /// and is there the next time.
    /// </summary>
    internal async Task<(IReadOnlyList<(Entry Entry, string File)> Captured, IReadOnlyList<string> Unreadable)> ReadAsync()
    {
        if (!Directory.Exists(_folder))
            return ([], []);

        var captured = new List<(Entry Entry, string File)>();
        var unreadable = new List<string>();
        foreach (var file in Directory.GetFiles(_folder, "*" + Suffix))
        {
            try
            {
                captured.Add((Read(await File.ReadAllBytesAsync(file)), file));
            }
            // The Domain's refusal is an ArgumentException, as in EntryMapping.
            catch (Exception e) when (e is JsonException or ArgumentException)
            {
                unreadable.Add(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }

        return ([.. captured.OrderBy(one => one.Entry.CreatedAt)], unreadable);
    }

    // A new entry in every way but its day, which is the day of the thought
    // and not the day the diary was opened.
    private static Entry Read(byte[] bytes)
    {
        var dto = JsonSerializer.Deserialize(bytes, StudyDiaryJson.Context.CapturedDto)
            ?? throw new JsonException("The file holds only null.");

        return new Entry(
            dto.Id, title: "", dto.Body, dto.CreatedOn, dto.CreatedAt,
            new ReviewState(1, dto.CreatedOn), modifiedAt: null, tags: [], source: null);
    }

    // Under a temporary name first, so the diary never meets half a file.
    private async Task WriteAsync(string path, byte[] bytes)
    {
        DiskSteps.CreateFolder(_folder);
        var temp = path + DataLayout.TempFileSuffix;
        await DiskSteps.WriteAsync(temp, bytes);
        await DiskSteps.ReplaceAsync(temp, path);
    }
}
