// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data;

/// <summary>
/// How many of its newest recovery copies the app keeps (DESIGN §7). The user
/// may ask for more than <see cref="Fewest"/>, and for no less: with none kept,
/// a damaged file would lock them out of their own diary.
/// </summary>
public static class RecoveryDepth
{
    /// <summary>What is kept until the user asks for more.</summary>
    public const int Fewest = 25;

    /// <summary>What a screen offers, the fewest first.</summary>
    public static IReadOnlyList<int> Choices { get; } = [Fewest, 50, 100];

    internal static int AtLeastTheFewest(int copies) => Math.Max(copies, Fewest);
}
