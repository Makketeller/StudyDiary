// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>What the diary says once, at the first start after Inse's file has moved.</summary>
internal static class MovedNotice
{
    /// <param name="folder">Where it is now.</param>
    /// <param name="leftBehind">The file it came from, when that couldn't be deleted, or null.</param>
    /// <param name="menu">The menu that has it, such as "Start menu", or null.</param>
    /// <param name="captureCommand">
    /// The command that quick capture's keys start where they are set by hand, or null.
    /// </param>
    public static string For(string folder, string? leftBehind, string? menu, string? captureCommand)
    {
        // Where a menu has it, the folder is of no use to most people. The
        // settings name it.
        var notice = menu is null
            ? $"All done! Inse is in {folder} now, and your diary is as it was."
            : $"All done! From now on you open Inse from your {menu}. Your diary is as it was.";
        if (leftBehind is not null)
            notice += $" The file it came from couldn't be deleted, so you can throw it away yourself: {leftBehind}";
        if (captureCommand is not null)
            notice += $"\nIf you gave quick capture a keyboard shortcut yourself, its command is now: {captureCommand}";
        return notice;
    }
}
