// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using System.Globalization;
using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>Where the sun and the moon are at each time of day (DESIGN §5).</summary>
public class SkyMomentShould
{
    private static SkyMoment At(string time) => SkyMoment.At(TimeOnly.Parse(time, CultureInfo.InvariantCulture));

    private static IEnumerable<TimeOnly> EveryMinute => Enumerable.Range(0, 24 * 60).Select(minute => default(TimeOnly).AddMinutes(minute));

    [Theory]
    [InlineData("07:00", 1, 0, 0, 0)]
    [InlineData("12:00", 0, 1, 0, 0)]
    [InlineData("19:00", 0, 0, 1, 0)]
    [InlineData("23:00", 0, 0, 0, 1)]
    [InlineData("02:00", 0, 0, 0, 1)]
    // Halfway from one to the next on the hour itself.
    [InlineData("05:00", 0.5, 0, 0, 0.5)]
    [InlineData("09:00", 0.5, 0.5, 0, 0)]
    [InlineData("17:00", 0, 0.5, 0.5, 0)]
    [InlineData("21:00", 0, 0, 0.5, 0.5)]
    [InlineData("08:45", 0.75, 0.25, 0, 0)]
    public void BeAPartOfTheDayOrOnTheWayToTheNext(string time, double morning, double day, double evening, double night)
    {
        var sky = At(time);

        Assert.Equal((morning, day, evening, night), (sky.Morning, sky.Day, sky.Evening, sky.Night));
    }

    [Theory]
    [InlineData("05:00", false, false, 0)]
    [InlineData("11:59", false, false, 1)]
    [InlineData("12:00", false, true, 1)]
    [InlineData("20:59", false, true, 0)]
    [InlineData("21:00", true, false, 0)]
    [InlineData("00:59", true, false, 1)]
    [InlineData("01:00", true, true, 1)]
    [InlineData("04:59", true, true, 0)]
    public void HaveTheSunAndThenTheMoonRiseOnTheLeftAndSetOnTheRight(string time, bool isMoonUp, bool isOnTheRight, double height)
    {
        var sky = At(time);

        Assert.Equal((isMoonUp, isOnTheRight), (sky.IsMoonUp, sky.IsOnTheRight));
        Assert.Equal(height, sky.Height, tolerance: 0.01);
    }

    [Fact]
    public void ChangeLittleFromOneMinuteToTheNext()
    {
        foreach (var time in EveryMinute)
        {
            var (now, next) = (SkyMoment.At(time), SkyMoment.At(time.AddMinutes(1)));

            Assert.Equal(1, now.Morning + now.Day + now.Evening + now.Night, tolerance: 1e-9);
            Assert.All([now.Morning, now.Day, now.Evening, now.Night, now.Height, now.Clearness], part => Assert.InRange(part, 0, 1));
            Assert.True(Math.Abs(next.Height - now.Height) < 0.01, $"It jumps at {time}.");
            Assert.True(Math.Abs(next.Night - now.Night) < 0.02, $"It goes dark at once at {time}.");
        }
    }

    [Fact]
    public void FadeWhileItMovesOverToTheOtherSide()
    {
        foreach (var time in EveryMinute)
        {
            var (now, next) = (SkyMoment.At(time), SkyMoment.At(time.AddMinutes(1)));
            var staysInSight = now.IsMoonUp == next.IsMoonUp;

            if (staysInSight && now.IsOnTheRight != next.IsOnTheRight)
                Assert.True(now.Clearness < 0.5 && next.Clearness < 0.5, $"It jumps over at {time}.");
        }

        Assert.Equal(1, At("11:50").Clearness);
        Assert.Equal(1, At("12:10").Clearness);
    }
}
