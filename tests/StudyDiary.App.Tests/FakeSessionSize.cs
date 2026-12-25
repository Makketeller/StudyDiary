// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

internal sealed class FakeSessionSize : ISessionSize
{
    public int Entries { get; private set; } = SessionSizes.Default;

    /// <summary>Thrown once the choice is in use, when set.</summary>
    public Exception? Failure { get; set; }

    public Task UseAsync(int entries)
    {
        Entries = entries;
        return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
    }
}
