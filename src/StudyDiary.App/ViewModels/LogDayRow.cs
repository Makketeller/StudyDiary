// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.
using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>One written day among all of them, as a button that opens it.</summary>
public sealed class LogDayRow
{
    private readonly Action _open;

    internal LogDayRow(DateOnly day, ImmutableArray<TextPiece> preview, bool isOnThePage, Action open)
    {
        Day = day;
        Preview = preview;
        IsOnThePage = isOnThePage;
        _open = open;
    }

    internal DateOnly Day { get; }

    /// <summary>The day of the month, such as "22". The month is beside it.</summary>
    public string Number => Day.Day.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Such as "Tuesday 22 December 2026".</summary>
    public string Name => TimeText.Day(Day);

    /// <summary>The first line written that day.</summary>
    public ImmutableArray<TextPiece> Preview { get; }

    /// <summary>Whether it is the day that all of them were opened from.</summary>
    public bool IsOnThePage { get; }

    public void Open() => _open();
}
