// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;

namespace StudyDiary.App.Tests;

/// <summary>Keeps the text of PDFs in memory.</summary>
internal sealed class FakePaperTexts : IPaperTexts
{
    public Dictionary<string, IReadOnlyList<string>> Kept { get; } = [];

    /// <summary>True to fail at every save, as a full disk does.</summary>
    public bool IsFull { get; set; }

    public Task<IReadOnlyList<string>?> ReadAsync(string pdfName) =>
        Task.FromResult(Kept.GetValueOrDefault(pdfName));

    public Task KeepAsync(string pdfName, IReadOnlyList<string> pages)
    {
        if (IsFull)
            throw new IOException("The disk is full.");

        Kept[pdfName] = pages;
        return Task.CompletedTask;
    }

    public void KeepOnly(IReadOnlySet<string> pdfNames)
    {
        foreach (var name in Kept.Keys.Where(name => !pdfNames.Contains(name)).ToList())
            Kept.Remove(name);
    }
}
