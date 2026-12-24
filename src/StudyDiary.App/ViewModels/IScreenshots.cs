// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Pictures of a part of the screen, which the user marks. An interface, since
/// each system has a way of its own (ARCHITECTURE).
/// </summary>
public interface IScreenshots
{
    /// <summary>
    /// Moves the app out of the way and lets the user take one. Null when they
    /// change their mind, and an <see cref="IOException"/> when the system
    /// can't do it.
    /// </summary>
    Task<NewImage?> TakeAsync();
}
