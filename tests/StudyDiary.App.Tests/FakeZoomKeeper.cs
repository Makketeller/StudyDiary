// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

internal sealed class FakeZoomKeeper : IZoomKeeper
{
    public Dictionary<string, int> Percents { get; } = [];

    public int? PercentOf(string text) => Percents.TryGetValue(text, out var percent) ? percent : null;

    public Task RememberAsync(string text, int percent)
    {
        Percents[text] = percent;
        return Task.CompletedTask;
    }
}
