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

/// <summary>Opens quick capture, and sees to it that it has keys.</summary>
/// <param name="open">Opens its window, or brings it to the front.</param>
internal sealed class QuickCapture(ICaptureShortcut shortcut, AppSettings settings, Action open)
    : IQuickCapture
{
    public void Open() => open();

    // Only the menu asks, and it leaves the keys out when they are not known.
    public async Task<ShortcutKeys?> FindKeysAsync()
    {
        try
        {
            return await shortcut.FindAsync();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
            return null;
        }
    }

    /// <summary>
    /// Gives it the suggested keys the first time, unless something else has
    /// them, and later keeps its keys on the program that is running. Nobody
    /// asked for this, so nothing is said when it fails.
    /// </summary>
    public async Task SetUpKeysAsync()
    {
        // Without settings the app can't know whether they were taken away.
        if (shortcut.CommandToSetByHand is not null || settings.CouldNotBeRead)
            return;

        try
        {
            if (await shortcut.FindAsync() is not null)
                await shortcut.FollowProgramAsync();
            else if (await shortcut.IsAnotherDiarysAsync())
                return;
            else if (!settings.HasSetCaptureKeys && !await shortcut.IsTakenAsync(ShortcutKeys.Suggested))
                await shortcut.SetAsync(ShortcutKeys.Suggested);

            if (!settings.HasSetCaptureKeys)
                await settings.RememberCaptureKeysWereSetAsync();
        }
        catch (Exception e) when (OutsideFailure.Is(e))
        {
        }
    }
}
