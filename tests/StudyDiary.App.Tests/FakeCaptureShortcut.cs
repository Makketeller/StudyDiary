// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>A system that remembers one shortcut, or fails to when told to.</summary>
internal sealed class FakeCaptureShortcut : ICaptureShortcut
{
    public string? CommandToSetByHand { get; init; }

    public ShortcutKeys? Keys { get; set; }

    /// <summary>What other programs have.</summary>
    public HashSet<ShortcutKeys> Taken { get; } = [];

    /// <summary>Thrown by whatever is asked next, when set.</summary>
    public Exception? Failure { get; set; }

    public Task<ShortcutKeys?> FindAsync() => Answer(Keys);

    public Task<bool> IsTakenAsync(ShortcutKeys keys) => Answer(Taken.Contains(keys));

    public bool IsAnotherDiarys { get; init; }

    public Task<bool> IsAnotherDiarysAsync() => Answer(IsAnotherDiarys);

    public Task SetAsync(ShortcutKeys keys) => Answer(Failure is null ? Keys = keys : null);

    public Task RemoveAsync() => Answer(Failure is null ? Keys = null : Keys);

    public int TimesFollowed { get; private set; }

    public Task FollowProgramAsync()
    {
        TimesFollowed++;
        return Task.CompletedTask;
    }

    private Task<T> Answer<T>(T answer) =>
        Failure is null ? Task.FromResult(answer) : Task.FromException<T>(Failure);
}
