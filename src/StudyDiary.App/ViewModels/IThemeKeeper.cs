// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What the whole app looks like: its theme, whether Puff is in it, and what
/// Puff wears. An interface, so view models stay free of Avalonia and of the
/// settings file (ARCHITECTURE).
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

    /// <summary>What Puff wears, and when.</summary>
    Wardrobe Wardrobe { get; }

    /// <summary>Dresses Puff by it at once, then remembers it.</summary>
    Task UseAsync(Wardrobe wardrobe);

    /// <summary>Whether Puff dances at the end of a review.</summary>
    bool PuffDances { get; }

    Task LetPuffDanceAsync(bool dances);

    /// <summary>Whether the larger dances have confetti.</summary>
    bool ThrowsConfetti { get; }

    Task ThrowConfettiAsync(bool throws);

    /// <summary>Dresses Puff for today, in an app left open past midnight.</summary>
    void NoticeANewDay();
}
