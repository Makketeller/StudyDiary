// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;

namespace StudyDiary.App.ViewModels;

/// <summary>When a copy was taken, in words.</summary>
internal static class TimeText
{
    /// <summary>Such as "today at 14:30", or the date once it is older.</summary>
    public static string When(DateTime takenAt, TimeProvider clock)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var day = DateOnly.FromDateTime(takenAt);
        var time = takenAt.ToString("HH:mm", CultureInfo.InvariantCulture);

        if (day == today)
            return $"today at {time}";
        if (day == today.AddDays(-1))
            return $"yesterday at {time}";

        return $"{day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} at {time}";
    }
}
