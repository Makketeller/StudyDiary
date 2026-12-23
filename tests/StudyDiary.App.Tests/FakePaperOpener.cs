// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App.Tests;

/// <summary>Opens the same made-up paper whatever the file, and keeps places in memory.</summary>
internal sealed class FakePaperOpener : IPaperOpener
{
    public FakePdfDocument Document { get; } = new();

    /// <summary>The last file opened.</summary>
    public string? Opened { get; private set; }

    /// <summary>Why nothing opens, when set.</summary>
    public string? Refusal { get; set; }

    /// <summary>What it is locked with, when set.</summary>
    public string? Password { get; set; }

    /// <summary>Awaited before a paper opens, when set.</summary>
    public Task? Delay { get; set; }

    public Dictionary<Guid, ReadingPlace> Places { get; } = [];

    public async Task<PdfOpening> OpenAsync(string file, string? password = null)
    {
        Opened = file;
        if (Delay is not null)
            await Delay;

        if (Password != password)
            return new PdfOpening.Locked();

        return Refusal is null ? new PdfOpening.Opened(Document) : new PdfOpening.Refused(Refusal);
    }

    public ReadingPlace? PlaceIn(Guid paperId) => Places.GetValueOrDefault(paperId);

    public Task RememberAsync(Guid paperId, ReadingPlace place)
    {
        Places[paperId] = place;
        return Task.CompletedTask;
    }
}
