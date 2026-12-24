// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.Versioning;
using Avalonia;

namespace StudyDiary.App.Tests;

[SupportedOSPlatform("windows")]
public class WindowsScreenshotsShould
{
    private const string OnlyOnWindows = "This is how Windows gives its screen.";

    public static bool IsWindows => OperatingSystem.IsWindows();

    [Fact(Skip = OnlyOnWindows, SkipUnless = nameof(IsWindows))]
    public void ReadAPartOfTheScreen()
    {
        var pixels = WindowsScreenshots.Read(new PixelRect(10, 20, 64, 48));

        Assert.Equal(64 * 48 * 4, pixels.Length);
    }
}
