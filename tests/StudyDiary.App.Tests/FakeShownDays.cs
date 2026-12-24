// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>Remembers the shown days without a file.</summary>
internal sealed class FakeShownDays : IShownDays
{
    public IReadOnlyDictionary<DateOnly, DateOnly> All { get; set; } = new Dictionary<DateOnly, DateOnly>();

    public Task RememberAsync(IReadOnlyDictionary<DateOnly, DateOnly> shown)
    {
        All = new Dictionary<DateOnly, DateOnly>(shown);
        return Task.CompletedTask;
    }
}
