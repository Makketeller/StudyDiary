// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Entries;

namespace StudyDiary.App.ViewModels;

/// <summary>A tag among others that can be pressed, wherever that is.</summary>
public interface IOfferedTag
{
    Tag Tag { get; }

    /// <summary>True while it is asked for, or asked to be left out.</summary>
    bool IsInUse { get; }

    /// <summary>What a press on it does.</summary>
    void Turn();
}
