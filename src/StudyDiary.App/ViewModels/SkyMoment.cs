// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// The sky over memory lane at a time of day (DESIGN §5). The hours are fixed,
/// since the app knows the computer's clock but not where on Earth it is.
/// </summary>
/// <param name="Morning">
/// How much of the sky is a morning's, from 0 to 1. The four parts of the day
/// always add up to 1.
/// </param>
/// <param name="IsMoonUp">Whether it is the moon that is up, and not the sun.</param>
/// <param name="Height">From 0, behind the hills, to 1, as high as it gets.</param>
/// <param name="IsOnTheRight">
/// Both rise on the left and set on the right, and never pass the text between.
/// </param>
/// <param name="Clearness">
/// Less than 1 for the few minutes in which it moves over to the other side.
/// </param>
public readonly record struct SkyMoment(
    double Morning, double Day, double Evening, double Night,
    bool IsMoonUp, double Height, bool IsOnTheRight, double Clearness)
{
    // Hours of the day.
    private const double MorningBegins = 5;
    private const double DayBegins = 9;
    private const double Noon = 12;
    private const double EveningBegins = 17;
    private const double NightBegins = 21;
    private const double MoonIsHighest = 25;
    private const double NightEnds = MorningBegins + 24;

    // From one part of the day to the next.
    private const double HoursToChange = 1;

    private const double HoursToMoveOver = 0.05;

    public static SkyMoment At(TimeOnly time)
    {
        var hour = time.ToTimeSpan().TotalHours;
        var (morning, day, evening, night) = (
            Since(MorningBegins, hour), Since(DayBegins, hour), Since(EveningBegins, hour), Since(NightBegins, hour));

        var isMoonUp = hour is < MorningBegins or >= NightBegins;
        // The hours after midnight belong to the night before.
        var (height, isOnTheRight, clearness) = isMoonUp
            ? Way(NightBegins, MoonIsHighest, NightEnds, hour < MorningBegins ? hour + 24 : hour)
            : Way(MorningBegins, Noon, NightBegins, hour);

        return new(morning - day, day - evening, evening - night, 1 - morning + night, isMoonUp, height, isOnTheRight, clearness);
    }

    // From 0 to 1 over the change into a part of the day, half of it before
    // and half after the hour itself.
    private static double Since(double begins, double hour) =>
        Math.Clamp((hour - begins) / HoursToChange + 0.5, 0, 1);

    // Fast near the hills and slow at the top, as the real ones.
    private static (double Height, bool IsOnTheRight, double Clearness) Way(
        double rises, double highest, double sets, double hour)
    {
        var isSetting = hour >= highest;
        var part = isSetting ? (sets - hour) / (sets - highest) : (hour - rises) / (highest - rises);
        return (Math.Sin(part * Math.PI / 2), isSetting, Math.Min(1, Math.Abs(hour - highest) / HoursToMoveOver));
    }
}
