// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.Versioning;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests;

/// <summary>
/// Real links, in a folder that is not the Start menu, so that Windows gives
/// their keys to nobody. They run on Windows only: nothing else can make them.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsCaptureShortcutShould : IDisposable
{
    private const string OnlyOnWindows = "Only Windows has such links.";

    // One of Windows' own, since a link can only be made to a real file.
    private static readonly string Program =
        Path.Combine(Environment.SystemDirectory, "notepad.exe");
    private static readonly string MovedProgram =
        Path.Combine(Environment.SystemDirectory, "cmd.exe");

    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "studydiary-tests-" + Guid.NewGuid().ToString("N"));

    public static bool IsWindows => OperatingSystem.IsWindows();

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public async Task FindNothingBeforeItIsSet() =>
        Assert.Null(await AShortcut().FindAsync());

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public async Task FindTheKeysThatWereSet()
    {
        ShortcutKeys[] all =
        [
            ShortcutKeys.Suggested,
            new("7", Control: true, Shift: true),
            new("F12", Control: true, Alt: true, Shift: true),
        ];

        foreach (var keys in all)
        {
            await AShortcut().SetAsync(keys);
            Assert.Equal(keys, await AShortcut().FindAsync());
        }

        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public async Task BeGoneOnceRemoved()
    {
        await AShortcut().SetAsync(ShortcutKeys.Suggested);

        await AShortcut().RemoveAsync();

        Assert.Null(await AShortcut().FindAsync());
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public async Task GetPastADamagedLink()
    {
        await AShortcut().SetAsync(ShortcutKeys.Suggested);
        var link = Assert.Single(Directory.GetFiles(_folder));

        foreach (var damage in new[] { "", "not a link" })
        {
            await File.WriteAllTextAsync(link, damage, TestContext.Current.CancellationToken);
            await AShortcut().SetAsync(ShortcutKeys.Suggested);
            Assert.Equal(ShortcutKeys.Suggested, await AShortcut().FindAsync());

            await File.WriteAllTextAsync(link, damage, TestContext.Current.CancellationToken);
            await AShortcut().RemoveAsync();
            Assert.Empty(Directory.GetFiles(_folder));
        }
    }

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public async Task FollowAProgramThatHasMoved()
    {
        await AShortcut().SetAsync(ShortcutKeys.Suggested);
        var link = Assert.Single(Directory.GetFiles(_folder));
        var before = await File.ReadAllBytesAsync(link, TestContext.Current.CancellationToken);

        await AShortcut().FollowProgramAsync();
        Assert.Equal(before, await File.ReadAllBytesAsync(link, TestContext.Current.CancellationToken));

        await AShortcut(MovedProgram).FollowProgramAsync();
        Assert.NotEqual(before, await File.ReadAllBytesAsync(link, TestContext.Current.CancellationToken));
        Assert.Equal(ShortcutKeys.Suggested, await AShortcut().FindAsync());
    }

    // The app was called StudyDiary until 0.21.0.
    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public async Task TakeTheNewNameOfTheApp()
    {
        await AShortcut().SetAsync(ShortcutKeys.Suggested);
        var link = Assert.Single(Directory.GetFiles(_folder));
        File.Move(link, Path.Combine(_folder, "StudyDiary quick capture.lnk"));
        Assert.Equal(ShortcutKeys.Suggested, await AShortcut().FindAsync());

        await AShortcut().FollowProgramAsync();

        Assert.Equal([link], Directory.GetFiles(_folder));
        Assert.Equal(ShortcutKeys.Suggested, await AShortcut().FindAsync());
    }

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public async Task NotTurnItselfOnWhenFollowingTheProgram()
    {
        await AShortcut().FollowProgramAsync();

        Assert.Null(await AShortcut().FindAsync());
    }

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public async Task FindTheSuggestedKeysFree() =>
        Assert.False(await AShortcut().IsTakenAsync(ShortcutKeys.Suggested));

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public async Task LeaveTheKeysWithTheWindowsLogoToWindows() =>
        Assert.True(await AShortcut().IsTakenAsync(new ShortcutKeys("N", Super: true)));

    private WindowsCaptureShortcut AShortcut(string? program = null) => new(_folder, program ?? Program);
}
