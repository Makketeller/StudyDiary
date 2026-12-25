// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What the guides and tips have shown on this computer. Kept with its
/// settings: a diary holds what was learned, not how the app was (DESIGN §7).
/// Nothing here is worth a word when it can't be saved: something may then be
/// shown twice.
/// </summary>
public interface IGuideKeeper
{
    /// <summary>True once the first start's question has had an answer.</summary>
    bool WasWelcomed { get; }

    Task RememberWelcomeAsync();

    /// <summary>Whether a tip shows the first time something is opened.</summary>
    bool ShowsTips { get; }

    Task ShowTipsAsync(bool shows);

    bool HasSeenTip(string tip);

    Task RememberTipAsync(string tip);

    /// <summary>The step a chapter was left at, from 0.</summary>
    int StepIn(string chapter);

    bool HasFinished(string chapter);

    Task RememberStepAsync(string chapter, int step);

    /// <summary>Gives the chapter its check mark, and begins it afresh the next time.</summary>
    Task RememberFinishedAsync(string chapter);
}
