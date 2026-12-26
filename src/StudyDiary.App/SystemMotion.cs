// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace StudyDiary.App;

/// <summary>
/// Whether the computer is set to show less motion, as people ask for who get
/// dizzy or distracted by it. Avalonia can't tell, so the system is asked.
/// </summary>
internal static partial class SystemMotion
{
    private const uint GetClientAreaAnimation = 0x1042;

    /// <summary>False also where the system has no such setting, or does not answer.</summary>
    public static async Task<bool> IsReducedAsync()
    {
        if (OperatingSystem.IsWindows())
            return IsReducedOnWindows();

        return GnomeCaptureShortcut.IsFor(Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP"))
            && await IsReducedInGnomeAsync(GnomeCaptureShortcut.RunGsettingsAsync);
    }

    /// <param name="gsettings">Runs it with these arguments and gives what it wrote.</param>
    internal static async Task<bool> IsReducedInGnomeAsync(Func<IReadOnlyList<string>, Task<string>> gsettings)
    {
        try
        {
            return (await gsettings(["get", "org.gnome.desktop.interface", "enable-animations"])).Trim() == "false";
        }
        catch (IOException)
        {
            return false;
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool IsReducedOnWindows() =>
        SystemParametersInfo(GetClientAreaAnimation, 0, out var isAnimated, 0) && !isAnimated;

    // LibraryImport writes the code that calls Windows while the app is built.
    [LibraryImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    [SupportedOSPlatform("windows")]
    private static partial bool SystemParametersInfo(
        uint action, uint parameter, [MarshalAs(UnmanagedType.Bool)] out bool answer, uint change);
}
