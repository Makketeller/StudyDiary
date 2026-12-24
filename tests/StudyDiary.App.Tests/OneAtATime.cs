// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.Tests;

/// <summary>
/// Stands in for the window's thread. What comes after an await goes on where
/// the current SynchronizationContext sends it. In the app that is the one
/// thread, and in a test without one it is any thread, so view models would
/// meet themselves halfway. This runs one piece at a time, in order.
/// </summary>
internal sealed class OneAtATime : SynchronizationContext
{
    private readonly Queue<(SendOrPostCallback Work, object? State)> _waiting = [];
    private bool _isRunning;

    public override void Post(SendOrPostCallback d, object? state)
    {
        lock (_waiting)
        {
            _waiting.Enqueue((d, state));
            if (_isRunning)
                return;

            _isRunning = true;
        }

        ThreadPool.QueueUserWorkItem(_ => Run());
    }

    // What is thrown here ends the test run, as it would end the app.
    private void Run()
    {
        SetSynchronizationContext(this);
        while (Next() is { } next)
            next.Work(next.State);
    }

    private (SendOrPostCallback Work, object? State)? Next()
    {
        lock (_waiting)
        {
            if (_waiting.TryDequeue(out var next))
                return next;

            _isRunning = false;
            return null;
        }
    }
}
