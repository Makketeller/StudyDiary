// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data.Tests;

public class ProfileLockShould : IDisposable
{
    private readonly TestProfile _profile = new();

    public void Dispose() => _profile.Dispose();

    [Fact]
    public void RefuseASecondHolder()
    {
        using var first = ProfileLock.TryTake(_profile.Folder);

        Assert.NotNull(first);
        Assert.Null(ProfileLock.TryTake(_profile.Folder));
    }

    [Fact]
    public void BeFreeAgainOnceLetGo()
    {
        ProfileLock.TryTake(_profile.Folder)!.Dispose();

        using var second = ProfileLock.TryTake(_profile.Folder);

        Assert.NotNull(second);
    }

    [Fact]
    public async Task WaitForAHolderThatIsAboutToLetGo()
    {
        var first = ProfileLock.TryTake(_profile.Folder)!;

        var waiting = ProfileLock.TakeOnceFreeAsync(_profile.Folder, TimeSpan.FromSeconds(30));
        Assert.False(waiting.IsCompleted);
        first.Dispose();

        using var second = await waiting;
        Assert.NotNull(second);
    }

    [Fact]
    public async Task NotWaitForeverForAHolderThatStays()
    {
        using var first = ProfileLock.TryTake(_profile.Folder);

        Assert.Null(await ProfileLock.TakeOnceFreeAsync(_profile.Folder, TimeSpan.FromMilliseconds(200)));
    }

    // What a crash leaves: the file, with nobody holding it.
    [Fact]
    public void IgnoreALockFileThatNobodyHolds()
    {
        Directory.CreateDirectory(_profile.Folder);
        File.WriteAllText(Path.Combine(_profile.Folder, "lock"), "");

        using var held = ProfileLock.TryTake(_profile.Folder);

        Assert.NotNull(held);
    }

    [Fact]
    public async Task LeaveAFirstRunAFirstRun()
    {
        using var held = ProfileLock.TryTake(_profile.Folder);

        Assert.IsType<OpenOutcome.NoProfile>(
            await JsonEntryStore.OpenAsync(_profile.Folder, _profile.Clock));
    }
}
