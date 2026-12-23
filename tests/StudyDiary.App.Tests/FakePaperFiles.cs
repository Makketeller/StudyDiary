// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;

namespace StudyDiary.App.Tests;

internal sealed class FakePaperFiles : IPaperFiles
{
    public List<string> Kept { get; } = [];

    /// <summary>Awaited before a PDF is kept, when set, as a slow stick is.</summary>
    public Task? Delay { get; set; }

    public async Task<string?> AddAsync(Stream pdf)
    {
        if (Delay is not null)
            await Delay;

        var content = await new StreamReader(pdf).ReadToEndAsync();
        if (!content.StartsWith("%PDF-", StringComparison.Ordinal))
            return null;

        var name = $"{Kept.Count + 1:D12}.pdf";
        Kept.Add(name);
        return name;
    }

    public string? Find(string name) => Kept.Contains(name) ? $"/diary/papers/{name}" : null;
}
