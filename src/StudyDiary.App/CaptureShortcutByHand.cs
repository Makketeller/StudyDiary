// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// For desktops whose keyboard settings the app can't reach. It gives the
/// command, and the user sets the shortcut there.
/// </summary>
internal sealed class CaptureShortcutByHand(string program) : ICaptureShortcut
{
    public string CommandToSetByHand => $"\"{program}\" {Program.CaptureArgument}";

    public Task<ShortcutKeys?> FindAsync() => Task.FromResult<ShortcutKeys?>(null);

    public Task<bool> IsTakenAsync(ShortcutKeys keys) => throw NotFromHere();

    public Task<bool> IsAnotherDiarysAsync() => throw NotFromHere();

    public Task SetAsync(ShortcutKeys keys) => throw NotFromHere();

    public Task RemoveAsync() => throw NotFromHere();

    public Task FollowProgramAsync() => Task.CompletedTask;

    private static InvalidOperationException NotFromHere() =>
        new("The shortcut is set by hand on this desktop.");
}
