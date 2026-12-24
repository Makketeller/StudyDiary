// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Data;
using StudyDiary.Domain.Entries;

namespace StudyDiary.App.Tests;

/// <summary>Keeps what quick capture leaves in memory.</summary>
internal sealed class FakeCaptures : ICaptures
{
    public FakeAttachments Attachments { get; } = new();

    IAttachments ICaptures.Attachments => Attachments;

    public List<Entry> Kept { get; } = [];

    public List<DayLog> KeptPosts { get; } = [];

    public UnfinishedCapture Unfinished { get; private set; } = UnfinishedCapture.None;

    /// <summary>Thrown when anything is kept, when set.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Thrown when unfinished words alone are kept, when set.</summary>
    public Exception? UnfinishedFailure { get; set; }

    /// <summary>What keeping waits for: nothing, unless a test sets it.</summary>
    public Task Wait { get; set; } = Task.CompletedTask;

    public async Task KeepAsync(Entry entry)
    {
        await Wait;
        if (Failure is not null)
            throw Failure;

        Kept.Add(entry);
    }

    public async Task KeepAsync(DayLog post)
    {
        await Wait;
        if (Failure is not null)
            throw Failure;

        KeptPosts.Add(post);
    }

    public async Task KeepUnfinishedAsync(UnfinishedCapture words)
    {
        await Wait;
        if ((Failure ?? UnfinishedFailure) is { } failure)
            throw failure;

        Unfinished = words;
    }

    public Task<UnfinishedCapture> TakeUnfinishedAsync() => Task.FromResult(Unfinished);
}
