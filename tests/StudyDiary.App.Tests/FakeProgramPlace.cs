// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>A program among the downloads, that moves when it is asked to.</summary>
internal sealed class FakeProgramPlace : IProgramPlace
{
    public string Program => "/downloads/Inse";

    public string Version => "1.1.0";

    public string StandardFolder => "/standard";

    public string UsualFolder { get; set; } = "/standard";

    public bool IsToBeOffered { get; set; } = true;

    /// <summary>The folders with something of the program's name in them.</summary>
    public HashSet<string> Taken { get; } = [];

    public bool IsAnswered { get; private set; }

    public string? MovedTo { get; private set; }

    public bool IsClosed { get; private set; }

    /// <summary>Thrown instead of a move, when set.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Called during a move, when set.</summary>
    public Action? WhileMoving { get; set; }

    public bool IsIn(string folder) => folder == "/downloads";

    public bool IsTakenIn(string folder) => Taken.Contains(folder);

    public Task RememberAnswerAsync()
    {
        IsAnswered = true;
        return Task.CompletedTask;
    }

    public Task MoveToAsync(string folder)
    {
        WhileMoving?.Invoke();
        if (Failure is not null)
            return Task.FromException(Failure);

        MovedTo = folder;
        return Task.CompletedTask;
    }

    public void Close() => IsClosed = true;
}
