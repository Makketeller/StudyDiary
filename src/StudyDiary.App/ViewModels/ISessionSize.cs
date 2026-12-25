// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// How many entries a session serves. An interface, so view models stay free
/// of the settings file (ARCHITECTURE).
/// </summary>
public interface ISessionSize
{
    /// <summary>One of <see cref="SessionSizes.Choices"/>.</summary>
    int Entries { get; }

    /// <summary>
    /// Holds from the next session on, then is remembered. A failure to
    /// remember leaves it in use.
    /// </summary>
    Task UseAsync(int entries);
}
