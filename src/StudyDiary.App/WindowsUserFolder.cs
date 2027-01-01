// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Runtime.Versioning;
using System.Security;
using System.Security.Principal;
using Microsoft.Win32;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App;

/// <summary>
/// The user's own folder, such as <c>C:\Users\Ada</c>, as Windows has it
/// written down. A program can be started with another one in its
/// environment, and Windows then finds its data folders in there.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class WindowsUserFolder
{
    private const string Profiles =
        @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList";

    /// <summary>False too when Windows doesn't say.</summary>
    public static bool IsAnotherThan(string folder)
    {
        try
        {
            using var user = WindowsIdentity.GetCurrent();
            return Registry.GetValue($@"{Profiles}\{user.User}", "ProfileImagePath", null) is string own
                && !string.Equals(
                    ProgramFile.RealPath(own), ProgramFile.RealPath(folder), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (OutsideFailure.Is(e) || e is SecurityException)
        {
            return false;
        }
    }
}
