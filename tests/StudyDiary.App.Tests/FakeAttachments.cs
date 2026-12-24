// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;

namespace StudyDiary.App.Tests;

/// <summary>
/// Keeps images in memory, named 000000000001.png and up. Whatever starts with
/// "no" is no image.
/// </summary>
internal sealed class FakeAttachments : IAttachments
{
    public Dictionary<string, string> Kept { get; } = [];

    /// <summary>Thrown when an image is added, when set.</summary>
    public Exception? Failure { get; set; }

    public async Task<string?> AddAsync(Stream image)
    {
        if (Failure is not null)
            throw Failure;

        var content = await new StreamReader(image).ReadToEndAsync();
        if (content.StartsWith("no", StringComparison.Ordinal))
            return null;

        var name = $"{Kept.Count + 1:D12}.png";
        Kept[name] = content;
        return name;
    }

    public Stream? Open(string name) =>
        Kept.TryGetValue(name, out var content) ? new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content)) : null;
}
