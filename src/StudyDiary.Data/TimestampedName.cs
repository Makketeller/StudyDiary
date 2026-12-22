// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Globalization;

namespace StudyDiary.Data;

/// <summary>
/// When something of the app's own was made, read from its name: a local
/// time, how far that was from UTC, and a counter for several in one second.
/// Compares in the order they were made (ARCHITECTURE).
/// </summary>
/// <param name="Offset">
/// Null for a name written before 0.4.0, which recorded none.
/// </param>
/// <param name="Counter">1 for the first in its second, then 2, 3 for _2, _3.</param>
internal sealed record TimestampedName(DateTime Time, TimeSpan? Offset, int Counter)
    : IComparable<TimestampedName>
{
    // A sign, two digits of hours and two of minutes.
    private const int OffsetLength = 5;

    /// <summary>
    /// Null for any name that is not one of ours. Every field is fixed-width,
    /// so the time is exactly as long as its format string.
    /// </summary>
    public static TimestampedName? Read(string name, string suffix = "")
    {
        if (!name.EndsWith(suffix, StringComparison.Ordinal))
            return null;

        var rest = name[..^suffix.Length];
        var timeLength = DataLayout.TimestampFormat.Length;

        if (rest.Length < timeLength
            || !DateTime.TryParseExact(rest[..timeLength], DataLayout.TimestampFormat,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return null;

        rest = rest[timeLength..];
        TimeSpan? offset = null;

        if (rest.StartsWith('+') || rest.StartsWith('-'))
        {
            if (rest.Length < OffsetLength
                || !TimeSpan.TryParseExact(rest[1..OffsetLength], "hhmm",
                    CultureInfo.InvariantCulture, out var size))
                return null;

            offset = rest[0] == '-' ? -size : size;
            rest = rest[OffsetLength..];
        }

        if (rest.Length == 0)
            return new(time, offset, 1);

        return rest[0] == '_'
            && int.TryParse(rest[1..], NumberStyles.None, CultureInfo.InvariantCulture,
                out var counter)
            && counter >= 2
                ? new(time, offset, counter)
                : null;
    }

    /// <summary>
    /// A name without an offset comes before every name with one: only
    /// versions before 0.4.0 wrote it, and they refuse a diary that a later
    /// one has saved, so none is ever written after.
    /// </summary>
    public int CompareTo(TimestampedName? other)
    {
        if (other is null)
            return 1;

        if (Offset is null != other.Offset is null)
            return Offset is null ? -1 : 1;

        var byTime = (Time - (Offset ?? TimeSpan.Zero))
            .CompareTo(other.Time - (other.Offset ?? TimeSpan.Zero));

        return byTime != 0 ? byTime : Counter.CompareTo(other.Counter);
    }
}
