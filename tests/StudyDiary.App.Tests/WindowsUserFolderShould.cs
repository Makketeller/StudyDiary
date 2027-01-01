// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.Versioning;

namespace StudyDiary.App.Tests;

[SupportedOSPlatform("windows")]
public class WindowsUserFolderShould
{
    private const string OnlyOnWindows = "It asks Windows.";

    public static bool IsWindows => OperatingSystem.IsWindows();

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public void KnowTheFolderOfWhoeverIsSignedIn() => Assert.False(WindowsUserFolder.IsAnotherThan(
        Environment.GetEnvironmentVariable("USERPROFILE")!));

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public void TellAFolderThatWasMadeUpForOneStart() =>
        Assert.True(WindowsUserFolder.IsAnotherThan(Path.Combine(Path.GetTempPath(), "inse-demo")));
}
