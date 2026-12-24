// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App;

/// <summary>
/// Fledge's entry in the menu of one kind of system. Every method can throw an
/// <see cref="IOException"/> or an <see cref="UnauthorizedAccessException"/>.
/// </summary>
internal interface IAppMenuEntry
{
    /// <summary>What the system calls its menu.</summary>
    string MenuName { get; }

    bool Exists { get; }

    /// <summary>Makes the entry, or makes it again.</summary>
    void Write();

    void Remove();

    /// <summary>Whether it starts the program that is running, and is whole.</summary>
    bool IsRight { get; }
}
