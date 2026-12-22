// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// A folder the app never deletes from, and how much it holds, so the user
/// can clean up by hand (DESIGN §7).
/// </summary>
public sealed record KeptFolder(string Folder, string Holds, long Bytes)
{
    private const double Step = 1000;

    public string Size => Bytes switch
    {
        0 => "empty",
        < 1_000_000 => $"{Rounded(Bytes / Step)} kB",
        _ => $"{Rounded(Bytes / (Step * Step))} MB",
    };

    private static string Rounded(double size) =>
        Math.Max(size, 0.1).ToString("0.#", CultureInfo.InvariantCulture);
}
