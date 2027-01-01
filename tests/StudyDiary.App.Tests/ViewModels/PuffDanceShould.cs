// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;

namespace StudyDiary.App.Tests.ViewModels;

public class PuffDanceShould
{
    private static List<DanceMoment> FramesOf(PuffDance dance) =>
        [.. Enumerable.Range(0, (int)(dance.Duration.TotalSeconds * 60) + 2).Select(i => dance.At(TimeSpan.FromSeconds(i / 60.0)))];

    [Theory]
    [InlineData(DanceKind.Small)]
    [InlineData(DanceKind.Big)]
    [InlineData(DanceKind.Finale)]
    public void BeginAndEndInItsPlace(DanceKind kind)
    {
        var dance = new PuffDance(kind);

        Assert.Equal(default, dance.At(TimeSpan.FromSeconds(-1)));
        Assert.Equal(default, dance.At(dance.Duration));
        Assert.Contains(FramesOf(dance), now => now.Above > 10);
    }

    // From one part of the dance to the next as well as within one.
    [Theory]
    [InlineData(DanceKind.Small)]
    [InlineData(DanceKind.Big)]
    [InlineData(DanceKind.Finale)]
    public void MoveWithoutAJerk(DanceKind kind)
    {
        var frames = FramesOf(new PuffDance(kind));

        Assert.All(frames.Zip(frames.Skip(1)), pair =>
        {
            var (before, now) = pair;
            Assert.InRange(now.Aside - before.Aside, -4, 4);
            Assert.InRange(now.Hip - before.Hip, -5, 5);
            Assert.InRange(now.Above - before.Above, -10, 10);
            Assert.InRange(now.Lean - before.Lean, -3, 3);
            Assert.InRange(now.Crouch - before.Crouch, -0.6, 0.6);
            Assert.InRange(now.Facing - before.Facing, -0.2, 0.2);
            Assert.InRange(now.LeftWing - before.LeftWing, -30, 30);
            Assert.InRange(now.RightWing - before.RightWing, -30, 30);
            Assert.InRange(now.LeftFoot.Above - before.LeftFoot.Above, -10, 10);
            Assert.InRange(now.RightFoot.Above - before.RightFoot.Above, -10, 10);
            Assert.InRange(now.HatAbove - before.HatAbove, -13, 13);
            // Once round is where it began.
            Assert.InRange(Math.Sin(now.Spin / 2) - Math.Sin(before.Spin / 2), -0.25, 0.25);
            Assert.InRange(Math.Sin(now.Somersault * Math.PI / 360) - Math.Sin(before.Somersault * Math.PI / 360), -0.15, 0.15);
        });
    }

    [Fact]
    public void BeOverBeforeAnyoneIsTiredOfIt()
    {
        foreach (var kind in (DanceKind[])[DanceKind.Small, DanceKind.Big, DanceKind.Finale])
            Assert.InRange(new PuffDance(kind).Duration, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15));
    }

    // The feet are up when the body is, and otherwise on the ground under it.
    [Theory]
    [InlineData(DanceKind.Small)]
    [InlineData(DanceKind.Big)]
    [InlineData(DanceKind.Finale)]
    public void KeepItsFeetUnderIt(DanceKind kind)
    {
        Assert.All(FramesOf(new PuffDance(kind)), now =>
        {
            Assert.True(now.Above > 12 || Math.Min(now.LeftFoot.Above, now.RightFoot.Above) < 15);
            Assert.InRange(now.LeftFoot.Above - now.Above, -7, 19);
            Assert.InRange(now.RightFoot.Above - now.Above, -7, 19);
            Assert.InRange(now.Hip - (now.LeftFoot.Aside + now.RightFoot.Aside) / 2, -25, 30);
        });
    }

    [Fact]
    public void ThrowTheHatOnlyWhenEverythingIsDone()
    {
        Assert.DoesNotContain(FramesOf(new PuffDance(DanceKind.Small)), now => now.HatAbove > 0);
        Assert.DoesNotContain(FramesOf(new PuffDance(DanceKind.Big)), now => now.HatAbove > 0);
        Assert.Contains(FramesOf(new PuffDance(DanceKind.Finale)), now => now.HatAbove > 100);
    }

    [Fact]
    public void HaveMoreConfettiForMore()
    {
        Assert.Empty(new PuffDance(DanceKind.Small).ConfettiAt);
        var big = Assert.Single(new PuffDance(DanceKind.Big).ConfettiAt);
        Assert.False(new PuffDance(DanceKind.Big).HasConfettiFalling);
        Assert.True(new PuffDance(DanceKind.Finale).HasConfettiFalling);

        // With the jump.
        var dance = new PuffDance(DanceKind.Big);
        Assert.InRange(dance.At(big).Above, 0, 5);
        Assert.True(dance.At(big + TimeSpan.FromSeconds(0.3)).Above > 20);
    }

    [Fact]
    public void LetConfettiFallForAsLongAsTheDanceLasts()
    {
        var lasts = new PuffDance(DanceKind.Finale).Duration;

        var pieces = ConfettiPiece.Fall(new Random(1), lasts);

        Assert.All(pieces, piece =>
        {
            Assert.InRange(piece.Across!.Value, 0, 1);
            Assert.Equal(0, piece.At(piece.Begins)!.Value.Y, precision: 6);
            Assert.True(piece.At(piece.Begins + TimeSpan.FromSeconds(1))!.Value.Y > 100);
        });
        for (var since = TimeSpan.FromSeconds(1); since < lasts; since += TimeSpan.FromSeconds(0.5))
            Assert.True(pieces.Count(piece => piece.At(since) is not null) > 40);
    }

    [Fact]
    public void ThrowConfettiUpwardsThatFallsAndFadesAway()
    {
        var pieces = ConfettiPiece.Throw(new Random(1), [TimeSpan.Zero, TimeSpan.FromSeconds(3)]);

        Assert.All(pieces, piece =>
        {
            Assert.InRange(piece.Colour, 0, ConfettiPiece.Colours - 1);
            Assert.Null(piece.At(piece.Begins - TimeSpan.FromMilliseconds(1)));
            Assert.Null(piece.At(piece.Begins + ConfettiPiece.Lasts));

            var up = piece.At(piece.Begins + TimeSpan.FromSeconds(0.4))!.Value;
            var late = piece.At(piece.Begins + ConfettiPiece.Lasts - TimeSpan.FromSeconds(0.1))!.Value;
            Assert.Equal(1, up.Strength);
            Assert.InRange(late.Strength, 0, 0.1);
            Assert.True(late.Y > up.Y);
        });
        Assert.True(pieces.Average(piece => piece.At(piece.Begins + TimeSpan.FromSeconds(0.4))!.Value.Y) < -100);
        Assert.Equal([TimeSpan.Zero, TimeSpan.FromSeconds(3)], pieces.Select(piece => piece.Begins).Distinct());
    }
}
