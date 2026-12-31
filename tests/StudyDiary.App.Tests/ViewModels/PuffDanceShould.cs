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
            Assert.InRange(now.Above - before.Above, -9, 9);
            Assert.InRange(now.Lean - before.Lean, -3, 3);
            Assert.InRange(now.Crouch - before.Crouch, -0.4, 0.4);
            Assert.InRange(now.LeftWing - before.LeftWing, -0.4, 0.4);
            Assert.InRange(now.RightWing - before.RightWing, -0.4, 0.4);
            Assert.InRange(now.HatAbove - before.HatAbove, -13, 13);
            // Once round is where it began.
            Assert.InRange(Math.Sin(now.Spin / 2) - Math.Sin(before.Spin / 2), -0.15, 0.15);
            Assert.InRange(Math.Sin(now.Somersault * Math.PI / 360) - Math.Sin(before.Somersault * Math.PI / 360), -0.15, 0.15);
        });
    }

    [Fact]
    public void LastLongerForMore()
    {
        var (small, big, finale) = (new PuffDance(DanceKind.Small), new PuffDance(DanceKind.Big), new PuffDance(DanceKind.Finale));

        Assert.True(small.Duration < big.Duration && big.Duration < finale.Duration);
        Assert.True(finale.Duration < TimeSpan.FromSeconds(8));
    }

    [Fact]
    public void BeTheBigOneWithAThrownHatInTheFinale()
    {
        var (big, finale) = (new PuffDance(DanceKind.Big), new PuffDance(DanceKind.Finale));

        Assert.Equal(big.Duration.TotalSeconds, PuffDance.LastJump.TotalSeconds, precision: 3);
        for (var since = TimeSpan.Zero; since < PuffDance.LastJump; since += TimeSpan.FromMilliseconds(50))
            Assert.Equal(big.At(since), finale.At(since));

        Assert.DoesNotContain(FramesOf(big), now => now.HatAbove > 0);
        Assert.Contains(FramesOf(finale), now => now.HatAbove > 100);
    }

    [Fact]
    public void ThrowConfettiUpwardsThatFallsAndFadesAway()
    {
        var pieces = ConfettiPiece.Throw(new Random(1));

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
        Assert.Equal([TimeSpan.Zero, PuffDance.LastJump], pieces.Select(piece => piece.Begins).Distinct());
    }
}
