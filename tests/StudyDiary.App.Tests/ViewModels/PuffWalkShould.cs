// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class PuffWalkShould
{
    private static readonly WalkMoment Here = WalkMoment.StandingAt(1000);

    private static List<WalkMoment> AllOf(PuffWalk walk) =>
        [.. Enumerable.Range(0, 201).Select(i => walk.At(walk.Duration * (i / 200.0)))];

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(-7)]
    public void BeginWherePuffIsAndEndStandingOnTheStone(int stones)
    {
        var to = Here.Place + stones * Lane.BetweenStones;
        var walk = new PuffWalk(Here, to);

        Assert.Equal((Here.Place, Here.Camera, 0), (walk.At(TimeSpan.Zero).Place, walk.At(TimeSpan.Zero).Camera, walk.At(TimeSpan.Zero).Above));
        Assert.Equal(WalkMoment.StandingAt(to), walk.At(walk.Duration));
        Assert.Equal(WalkMoment.StandingAt(to), walk.At(walk.Duration * 2));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(-2, false)]
    [InlineData(3, true)]
    [InlineData(-7, true)]
    public void WalkToADayCloseByAndFlyFurther(int stones, bool flies)
    {
        var all = AllOf(new PuffWalk(Here, Here.Place + stones * Lane.BetweenStones));

        Assert.Equal(flies, all.Any(now => now.Stride.Flying > 0));
        Assert.Equal(!flies, all.Any(now => now.Stride.Walking > 0));
        Assert.Equal(flies, all.Any(now => now.Above > 10));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(-5)]
    public void LookAndGoTheRightWayAllTheTime(int stones)
    {
        var all = AllOf(new PuffWalk(Here, Here.Place + stones * Lane.BetweenStones));

        Assert.All(all.Zip(all.Skip(1)), pair => Assert.True(Math.Sign(stones) * (pair.Second.Place - pair.First.Place) >= 0));
        Assert.All(all, now => Assert.True(Math.Sign(stones) * now.Stride.Turn >= 0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void NeverJump(int stones)
    {
        var all = AllOf(new PuffWalk(Here, Here.Place + stones * Lane.BetweenStones));
        var most = 0.02 * stones * Lane.BetweenStones;

        Assert.All(all.Zip(all.Skip(1)), pair =>
        {
            Assert.InRange(Math.Abs(pair.Second.Place - pair.First.Place), 0, most);
            Assert.InRange(Math.Abs(pair.Second.Camera - pair.First.Camera), 0, most);
            Assert.InRange(Math.Abs(pair.Second.Above - pair.First.Above), 0, 3);
        });
    }

    [Fact]
    public void GoOnFromTheMiddleOfAnotherWay()
    {
        var flight = new PuffWalk(Here, Here.Place + 7 * Lane.BetweenStones);
        var inTheAir = flight.At(flight.Duration / 2);

        // Back to a stone right under it: it lands and does not drop.
        var landing = new PuffWalk(inTheAir, inTheAir.Place - 50);

        Assert.Equal((inTheAir.Place, inTheAir.Camera, inTheAir.Above), landing.At(TimeSpan.Zero) is var now ? (now.Place, now.Camera, now.Above) : default);
        Assert.Contains(AllOf(landing), moment => moment.Stride.Flying > 0);
        Assert.Equal(WalkMoment.StandingAt(inTheAir.Place - 50), landing.At(landing.Duration));
    }

    // Nobody waits for it, but it should not still be on its way at the next press either.
    [Fact]
    public void NeverTakeMoreThanAFewSeconds() =>
        Assert.All(Enumerable.Range(1, 7), stones => Assert.InRange(
            new PuffWalk(Here, Here.Place + stones * Lane.BetweenStones).Duration, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3)));
}
