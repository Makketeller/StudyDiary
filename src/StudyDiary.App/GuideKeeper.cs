// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data;

namespace StudyDiary.App;

/// <summary>Keeps what the guides and tips have shown in <c>settings.json</c>.</summary>
internal sealed class GuideKeeper(AppSettings settings) : IGuideKeeper
{
    public bool WasWelcomed => settings.HasBeenWelcomed;

    public Task RememberWelcomeAsync() => TryAsync(settings.RememberWelcomeAsync);

    public bool ShowsTips => settings.ShowsTips;

    public Task ShowTipsAsync(bool shows) => TryAsync(() => settings.SetShowsTipsAsync(shows));

    public bool HasSeenTip(string tip) => settings.HasSeenTip(tip);

    public Task RememberTipAsync(string tip) => TryAsync(() => settings.RememberTipAsync(tip));

    public int StepIn(string chapter) => settings.GuideStepIn(chapter);

    public bool HasFinished(string chapter) => settings.HasFinishedChapter(chapter);

    public Task RememberStepAsync(string chapter, int step) =>
        TryAsync(() => settings.RememberGuideStepAsync(chapter, step));

    public Task RememberFinishedAsync(string chapter) =>
        TryAsync(() => settings.RememberFinishedChapterAsync(chapter));

    // Nobody is waiting for these, so a failure has nowhere to go but here.
    private static async Task TryAsync(Func<Task> save)
    {
        try
        {
            await save();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }
}
