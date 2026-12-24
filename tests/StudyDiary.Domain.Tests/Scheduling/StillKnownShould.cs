// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.Domain.Scheduling;

namespace StudyDiary.Domain.Tests.Scheduling;

public class StillKnownShould
{
    private static readonly DateOnly Day = new(2026, 12, 22);

    // On the shipped ladder a month is waited in box 3, so a pass there leads
    // to box 4.
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    public void BeTrueOncePassedAfterAMonth(int box, bool expected) =>
        Assert.Equal(expected, StillKnown.IsTrueOf(new ReviewState(box, Day), LeitnerLadder.Default));

    [Fact]
    public void EndWithAFail()
    {
        var failed = new LeitnerScheduler().Advance(
            new ReviewState(5, Day), ReviewOutcome.Fail, Day.AddYears(1), LeitnerLadder.Default);

        Assert.False(StillKnown.IsTrueOf(failed, LeitnerLadder.Default));
    }

    // The wait decides and not the number of the box.
    [Theory]
    [InlineData(29, IntervalUnit.Day, false)]
    [InlineData(30, IntervalUnit.Day, true)]
    [InlineData(1, IntervalUnit.Month, true)]
    [InlineData(1, IntervalUnit.Year, true)]
    public void FollowAnotherLadder(int count, IntervalUnit unit, bool expected)
    {
        var ladder = new LeitnerLadder([new(count, unit), new(2, IntervalUnit.Year)]);

        Assert.Equal(expected, StillKnown.IsTrueOf(new ReviewState(2, Day), ladder));
    }

    [Fact]
    public void ManageABoxAboveAShrunkLadder()
    {
        var ladder = new LeitnerLadder([new(1, IntervalUnit.Day), new(1, IntervalUnit.Month)]);

        Assert.True(StillKnown.IsTrueOf(new ReviewState(5, Day), ladder));
    }
}
