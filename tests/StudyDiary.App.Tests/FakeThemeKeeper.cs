// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>Remembers what was picked, or fails to when told to.</summary>
internal sealed class FakeThemeKeeper : IThemeKeeper
{
    public Theme Current { get; private set; } = Theme.Default;

    /// <summary>Thrown once the choice is in use, when set.</summary>
    public Exception? Failure { get; set; }

    public Task UseAsync(Theme theme)
    {
        Current = theme;
        return Kept();
    }

    public bool ShowsPuff { get; private set; } = true;

    public Task ShowPuffAsync(bool shows)
    {
        ShowsPuff = shows;
        return Kept();
    }

    public Wardrobe Wardrobe { get; private set; } = new();

    public Task UseAsync(Wardrobe wardrobe)
    {
        Wardrobe = wardrobe;
        return Kept();
    }

    public bool PuffDances { get; private set; } = true;

    public Task LetPuffDanceAsync(bool dances)
    {
        PuffDances = dances;
        return Kept();
    }

    public bool ThrowsConfetti { get; private set; } = true;

    public Task ThrowConfettiAsync(bool throws)
    {
        ThrowsConfetti = throws;
        return Kept();
    }

    /// <summary>How often Puff was dressed for a new day.</summary>
    public int NewDays { get; private set; }

    public void NoticeANewDay() => NewDays++;

    private Task Kept() => Failure is null ? Task.CompletedTask : Task.FromException(Failure);
}
