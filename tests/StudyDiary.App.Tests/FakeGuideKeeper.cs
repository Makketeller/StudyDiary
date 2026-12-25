// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>
/// Remembers what the guides have shown without a file. As in a diary that has
/// been in use for long: no welcome, and no tips in the way of another test.
/// </summary>
internal sealed class FakeGuideKeeper : IGuideKeeper
{
    public bool WasWelcomed { get; set; } = true;

    public bool ShowsTips { get; set; }

    public HashSet<string> SeenTips { get; } = [];

    public Dictionary<string, int> Steps { get; } = [];

    public HashSet<string> Finished { get; } = [];

    public Task RememberWelcomeAsync()
    {
        WasWelcomed = true;
        return Task.CompletedTask;
    }

    public Task ShowTipsAsync(bool shows)
    {
        ShowsTips = shows;
        return Task.CompletedTask;
    }

    public bool HasSeenTip(string tip) => SeenTips.Contains(tip);

    public Task RememberTipAsync(string tip)
    {
        SeenTips.Add(tip);
        return Task.CompletedTask;
    }

    public int StepIn(string chapter) => Steps.GetValueOrDefault(chapter);

    public bool HasFinished(string chapter) => Finished.Contains(chapter);

    public Task RememberStepAsync(string chapter, int step)
    {
        Steps[chapter] = step;
        return Task.CompletedTask;
    }

    public Task RememberFinishedAsync(string chapter)
    {
        Steps.Remove(chapter);
        Finished.Add(chapter);
        return Task.CompletedTask;
    }
}
