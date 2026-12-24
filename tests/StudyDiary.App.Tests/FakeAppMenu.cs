// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>A menu that says yes, or no when told to.</summary>
internal sealed class FakeAppMenu : IAppMenu
{
    public string Name => "app menu";

    public bool HasFledge { get; set; }

    public bool IsToBeOffered => !HasFledge && !IsAnswered;

    public bool IsAnswered { get; private set; }

    /// <summary>Thrown instead of a change, when set.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Thrown instead of remembering the answer, when set.</summary>
    public Exception? MemoryFailure { get; set; }

    public void Add() => Change(true);

    public void Remove() => Change(false);

    public Task RememberAnswerAsync()
    {
        if (MemoryFailure is not null)
            return Task.FromException(MemoryFailure);

        IsAnswered = true;
        return Task.CompletedTask;
    }

    private void Change(bool hasFledge)
    {
        if (Failure is not null)
            throw Failure;

        HasFledge = hasFledge;
    }
}
