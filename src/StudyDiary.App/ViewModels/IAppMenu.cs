// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Fledge's place among the computer's other apps (DESIGN §10). An interface,
/// so view models stay free of the system's own way of keeping one.
/// </summary>
public interface IAppMenu
{
    /// <summary>What this system calls it, such as "app menu".</summary>
    string Name { get; }

    bool HasFledge { get; }

    /// <summary>
    /// False once it was offered and answered, and while Fledge is in it.
    /// </summary>
    bool IsToBeOffered { get; }

    /// <exception cref="IOException">The system said no.</exception>
    /// <exception cref="UnauthorizedAccessException">The system said no.</exception>
    void Add();

    /// <inheritdoc cref="Add"/>
    void Remove();

    /// <summary>Remembers that it was offered, whatever the answer was.</summary>
    Task RememberAnswerAsync();
}
