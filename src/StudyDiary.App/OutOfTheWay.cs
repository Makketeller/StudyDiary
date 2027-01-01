// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;

namespace StudyDiary.App;

/// <summary>A window that must not be in the picture that is taken of the screen.</summary>
internal static class OutOfTheWay
{
    // Until the desktop has drawn what was behind it, with its animation.
    private static readonly TimeSpan TimeToGo = TimeSpan.FromMilliseconds(350);

    /// <summary>
    /// Does something while the window is gone, and has it back in front, where
    /// and as large as it was, whatever happens. Hidden, and not minimized: GNOME doesn't let a program
    /// bring back a window that is minimized.
    /// </summary>
    public static async Task<T> WhileAsync<T>(Window window, Func<Task<T>> action)
    {
        var (state, position) = (window.WindowState, window.Position);
        window.Hide();
        try
        {
            await Task.Delay(TimeToGo);
            return await action();
        }
        finally
        {
            // A window the user maximized would come back at its usual size: the
            // desktop forgets, and on Windows Avalonia shows it in the state
            // the app gave it last. Right before it shows, once both have.
            window.WindowState = state;
            window.Show();
            if (state == WindowState.Normal)
                window.Position = position;
            window.Activate();
        }
    }
}
