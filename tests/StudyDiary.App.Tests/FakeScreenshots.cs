// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>Takes the picture it is given, or none, or fails when told to.</summary>
internal sealed class FakeScreenshots : IScreenshots
{
    public NewImage? Next { get; set; }

    /// <summary>Thrown instead, when set.</summary>
    public Exception? Failure { get; set; }

    /// <summary>What the user takes their time for.</summary>
    public Task Wait { get; set; } = Task.CompletedTask;

    public int TimesTaken { get; private set; }

    public async Task<NewImage?> TakeAsync()
    {
        TimesTaken++;
        await Wait;
        return Failure is null ? Next : throw Failure;
    }
}
