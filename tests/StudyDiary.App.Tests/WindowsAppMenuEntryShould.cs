// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.Versioning;

namespace StudyDiary.App.Tests;

/// <summary>
/// Real links, in a folder that is not the Start menu. They run on Windows
/// only: nothing else can make them.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsAppMenuEntryShould : IDisposable
{
    private const string OnlyOnWindows = "Only Windows has such links.";

    // Two of Windows' own, since a link can only be made to a real file.
    private static readonly string Program = Path.Combine(Environment.SystemDirectory, "notepad.exe");
    private static readonly string MovedProgram = Path.Combine(Environment.SystemDirectory, "cmd.exe");

    private readonly string _folder = Directory.CreateTempSubdirectory("studydiary-tests-").FullName;

    public static bool IsWindows => OperatingSystem.IsWindows();

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public void BeThereOnceWrittenAndGoneOnceRemoved()
    {
        var entry = new WindowsAppMenuEntry(_folder, Program);
        Assert.False(entry.Exists);

        entry.Write();
        Assert.True(entry.Exists);
        Assert.True(entry.IsRight);

        entry.Remove();
        Assert.False(entry.Exists);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public void FollowAProgramThatHasMoved()
    {
        new WindowsAppMenuEntry(_folder, Program).Write();
        var moved = new WindowsAppMenuEntry(_folder, MovedProgram);
        Assert.False(moved.IsRight);

        moved.Write();

        Assert.True(moved.IsRight);
        Assert.Single(Directory.GetFiles(_folder));
    }
}
