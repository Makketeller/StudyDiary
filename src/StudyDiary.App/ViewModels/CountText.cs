// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;
using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>How many there are of something, as it is said at the start of a line.</summary>
internal static class CountText
{
    private static readonly ImmutableArray<string> SmallNumbers =
        ["Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven", "Twelve", "Thirteen"];

    /// <summary>Such as "Two", and "14" once the word would be long. For more than one.</summary>
    public static string Several(int count) =>
        count - 2 < SmallNumbers.Length ? SmallNumbers[count - 2] : count.ToString(CultureInfo.InvariantCulture);

    /// <summary>Such as "One thing" or "Two things".</summary>
    public static string Things(int count) => count switch
    {
        0 => "Nothing",
        1 => "One thing",
        _ => $"{Several(count)} things",
    };
}
