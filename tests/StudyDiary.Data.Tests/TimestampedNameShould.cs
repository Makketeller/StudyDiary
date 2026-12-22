// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.Data.Tests;

public class TimestampedNameShould
{
    private static TimestampedName Read(string name)
    {
        var read = TimestampedName.Read(name);
        Assert.NotNull(read);
        return read;
    }

    [Theory]
    [InlineData("2026-10-06_00-30-00", true)]
    [InlineData("2026-10-06_00-30-00_2", true)]
    [InlineData("2026-10-06_00-30-00+0200", true)]
    [InlineData("2026-10-06_00-30-00-0330_12", true)]
    [InlineData("2026-10-06_00-30-00+", false)]
    [InlineData("2026-10-06_00-30-00+02", false)]
    [InlineData("2026-10-06_00-30-00+9900", false)]
    [InlineData("2026-10-06_00-30-00+0200x", false)]
    [InlineData("2026-10-06_00-30-00+0200_1", false)]
    [InlineData("+0200", false)]
    public void RecogniseOnlyNamesOfItsOwn(string name, bool isOurs) =>
        Assert.Equal(isOurs, TimestampedName.Read(name) is not null);

    [Fact]
    public void ReadEveryPartOfAName() =>
        Assert.Equal(
            new TimestampedName(
                new DateTime(2026, 10, 6, 14, 30, 5), new TimeSpan(-3, -30, 0), 3),
            Read("2026-10-06_14-30-05-0330_3"));

    [Fact]
    public void RecogniseANameOnlyWithTheSuffixAskedFor()
    {
        Assert.NotNull(TimestampedName.Read("2026-10-06_00-30-00+0200.zip", ".zip"));
        Assert.Null(TimestampedName.Read("2026-10-06_00-30-00+0200", ".zip"));
        Assert.Null(TimestampedName.Read("2026-10-06_00-30-00+0200.zip"));
    }

    // Clocks in most of Europe go from 02:59 back to 02:00 on this night.
    [Fact]
    public void OrderTheHourThatComesTwiceByWhichCameFirst() =>
        Assert.True(
            Read("2026-10-25_02-50-00+0200").CompareTo(Read("2026-10-25_02-10-00+0100")) < 0);

    [Fact]
    public void OrderNamesFromOneSecondByTheirCounter() =>
        Assert.True(
            Read("2026-10-06_00-30-00+0200_2").CompareTo(Read("2026-10-06_00-30-00+0200_10")) < 0);

    [Fact]
    public void PutANameWithoutAnOffsetBeforeEveryNameWithOne() =>
        Assert.True(
            Read("2026-10-06_00-30-00_9").CompareTo(Read("2026-10-06_00-30-00+1400")) < 0);

    [Theory]
    [InlineData(2, "2026-10-06_14-30-05+0200")]
    [InlineData(0, "2026-10-06_14-30-05+0000")]
    [InlineData(-3.5, "2026-10-06_14-30-05-0330")]
    public void ReadBackTheNameGivenToThisMoment(double offsetInHours, string expected)
    {
        var offset = TimeSpan.FromHours(offsetInHours);
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 10, 6, 14, 30, 5, offset));

        var name = DataLayout.TimestampNow(clock);

        Assert.Equal(expected, name);
        Assert.Equal(offset, Read(name).Offset);
    }
}
