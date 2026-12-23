// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;
using System.Text.Json;

namespace StudyDiary.Data;

/// <summary>
/// Copies log posts between the Domain shape and the file shape, under the
/// same rules as <see cref="EntryMapping"/>.
/// </summary>
internal static class DayLogMapping
{
    public static DayLogDto ToDto(DayLog post) => new()
    {
        Id = post.Id,
        Body = post.Body,
        CreatedOn = post.CreatedOn,
        CreatedAt = post.CreatedAt,
        ModifiedAt = post.ModifiedAt,
    };

    /// <summary>
    /// Every post in the file, or a <see cref="JsonException"/> if any of them
    /// is impossible: refused by the Domain, null, or sharing an id with an
    /// earlier one. Nothing is skipped (DESIGN §7).
    /// </summary>
    public static IReadOnlyList<DayLog> ToDayLogs(IReadOnlyList<DayLogDto> dtos)
    {
        var posts = new List<DayLog>(dtos.Count);
        var ids = new HashSet<Guid>();

        for (var i = 0; i < dtos.Count; i++)
        {
            var path = $"$.dayLogs[{i}]";
            var dto = dtos[i] ?? throw Damaged(path, "The log post is null.");
            var post = ToDayLog(dto, path);

            if (!ids.Add(post.Id))
                throw Damaged(path, $"Log post {post.Id} appears more than once.");

            posts.Add(post);
        }

        return posts;
    }

    // ArgumentException and nothing wider, as for an entry (ARCHITECTURE).
    private static DayLog ToDayLog(DayLogDto dto, string path)
    {
        try
        {
            return new DayLog(dto.Id, dto.Body, dto.CreatedOn, dto.CreatedAt, dto.ModifiedAt);
        }
        catch (ArgumentException e)
        {
            throw Damaged(path, $"Log post {dto.Id} is invalid: {e.Message}", e);
        }
    }

    private static JsonException Damaged(string path, string message, Exception? inner = null) =>
        new(message, path, lineNumber: null, bytePositionInLine: null, inner);
}
