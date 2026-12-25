// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// How many entries a session serves before it offers a place to stop (DESIGN
/// §4). A rule of the screens and not of the domain, so its bounds are here.
/// </summary>
public static class SessionSizes
{
    public const int Default = 10;

    public static IReadOnlyList<int> Choices { get; } = [5, Default, 20, 30];

    /// <summary>
    /// The size to use for what the settings hold. Anything that is not offered,
    /// such as a number typed into the file, is the default.
    /// </summary>
    public static int From(int? kept) => kept is { } size && Choices.Contains(size) ? size : Default;
}
