// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What the whole app looks like: its theme, and whether Puff is in it. An interface, so view models stay
/// free of Avalonia and of the settings file (ARCHITECTURE).
/// </summary>
public interface IThemeKeeper
{
    Theme Current { get; }

    /// <summary>
    /// Draws the app in this theme at once, then remembers it. A failure to
    /// remember leaves the app in it.
    /// </summary>
    Task UseAsync(Theme theme);

    /// <summary>Whether Puff, the bird, is on the pages (DESIGN §10).</summary>
    bool ShowsPuff { get; }

    /// <summary>Shows or hides Puff at once, then remembers it.</summary>
    Task ShowPuffAsync(bool shows);
}
