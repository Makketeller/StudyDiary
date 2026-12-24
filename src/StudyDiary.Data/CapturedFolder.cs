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
    private const string UnfinishedFileName = "unfinished.json";

    private readonly string _folder = Path.Combine(profileFolder, DataLayout.CapturedFolderName);

    public IAttachments Attachments { get; } = new AttachmentFolder(profileFolder);

    private string UnfinishedPath => Path.Combine(_folder, UnfinishedFileName);

    public Task KeepAsync(Entry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return KeepAsync(new CapturedDto
        {
            Id = entry.Id,
            Title = entry.Title,
            Tags = [.. entry.Tags.Select(tag => tag.Name)],
            Body = entry.Body,
            CreatedOn = entry.CreatedOn,
            CreatedAt = entry.CreatedAt,
        });
    }

    public Task KeepAsync(DayLog post)
    {
        ArgumentNullException.ThrowIfNull(post);

        return KeepAsync(new CapturedDto
        {
            Id = post.Id,
            IsLogPost = true,
            Body = post.Body,
            CreatedOn = post.CreatedOn,
            CreatedAt = post.CreatedAt,
        });
    }

    private Task KeepAsync(CapturedDto dto) => WriteAsync(
        Path.Combine(_folder, dto.Id + Suffix),
        JsonSerializer.SerializeToUtf8Bytes(dto, StudyDiaryJson.Context.CapturedDto));

    public async Task KeepUnfinishedAsync(UnfinishedCapture words)
    {
        ArgumentNullException.ThrowIfNull(words);

        var all = (await ReadUnfinishedAsync()).Then(words);
        await WriteAsync(UnfinishedPath, JsonSerializer.SerializeToUtf8Bytes(
            new UnfinishedCaptureDto
            {
                Title = all.Title,
                TagsTyped = all.Tags,
                Body = all.Body,
                LogBody = all.LogBody,
            },
            StudyDiaryJson.Context.UnfinishedCaptureDto));
    }

    public async Task<UnfinishedCapture> TakeUnfinishedAsync()
    {
        var words = await ReadUnfinishedAsync();
        if (File.Exists(UnfinishedPath))
            DiskSteps.DeleteOutdated(UnfinishedPath);
        return words;
    }

    private async Task<UnfinishedCapture> ReadUnfinishedAsync()
    {
        if (!File.Exists(UnfinishedPath))
            return UnfinishedCapture.None;

        try
        {
            var dto = JsonSerializer.Deserialize(
                await File.ReadAllBytesAsync(UnfinishedPath), StudyDiaryJson.Context.UnfinishedCaptureDto);
            return dto is null
                ? UnfinishedCapture.None
                : new UnfinishedCapture(dto.Title, dto.TagsTyped, dto.Body, dto.LogBody);
        }
        // Edited by hand, since the app writes it whole or not at all. The
        // window must open all the same.
        catch (JsonException)
        {
            return UnfinishedCapture.None;
        }
    }

    /// <summary>
    /// Every thought waiting, oldest first, each with its file, and the files
    /// that hold none. One that another program holds just now is left out,
    /// and is there the next time.
    /// </summary>
    internal async Task<(IReadOnlyList<Captured> Captured, IReadOnlyList<string> Unreadable)> ReadAsync()
    {
        if (!Directory.Exists(_folder))
            return ([], []);

        var captured = new List<Captured>();
        var unreadable = new List<string>();
        foreach (var file in Directory.GetFiles(_folder, "*" + Suffix)
            .Where(file => Path.GetFileName(file) != UnfinishedFileName))
        {
            try
            {
                captured.Add(Read(await File.ReadAllBytesAsync(file), file));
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

        return ([.. captured.OrderBy(one => one.CreatedAt)], unreadable);
    }

    // New in every way but its day, which is the day of the thought and not
    // the day the diary was opened.
    private static Captured Read(byte[] bytes, string file)
    {
        var dto = JsonSerializer.Deserialize(bytes, StudyDiaryJson.Context.CapturedDto)
            ?? throw new JsonException("The file holds only null.");

        return dto.IsLogPost
            ? new Captured(dto.CreatedAt, file, Entry: null, new DayLog(
                dto.Id, dto.Body, dto.CreatedOn, dto.CreatedAt, modifiedAt: null))
            : new Captured(dto.CreatedAt, file, new Entry(
                dto.Id, dto.Title, dto.Body, dto.CreatedOn, dto.CreatedAt,
                new ReviewState(1, dto.CreatedOn), modifiedAt: null,
                dto.Tags.Select(name => new Tag(name)), source: null), Post: null);
    }

    /// <summary>One thought and its file: an entry or a post, never both.</summary>
    internal sealed record Captured(DateTimeOffset CreatedAt, string File, Entry? Entry, DayLog? Post);

    // Under a temporary name first, so the diary never meets half a file.
    private async Task WriteAsync(string path, byte[] bytes)
    {
        DiskSteps.CreateFolder(_folder);
        var temp = path + DataLayout.TempFileSuffix;
        await DiskSteps.WriteAsync(temp, bytes);
        await DiskSteps.ReplaceAsync(temp, path);
    }
}
