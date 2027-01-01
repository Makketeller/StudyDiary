// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Puff's dances at the end of a review (DESIGN §10): disco for a small feat,
/// happy feet for a big one, and the Puff dance when everything is done. That is the
/// bird dance of every party, beak, wings, tail and clap, and then the hat in the
/// air. Nobody waits for them: every button and key works meanwhile.
/// </summary>
public sealed class PuffDance
{
    // A body takes a moment for everything, so what shows is the mean of the
    // last few instants. That also takes it from one move to the next.
    private const int Instants = 6;
    private static readonly TimeSpan BetweenInstants = TimeSpan.FromMilliseconds(14);

    // Wings and a hat come a little after the body.
    private static readonly TimeSpan WhatIsLooseComesAfter = TimeSpan.FromMilliseconds(55);

    // How long a beat is, in seconds.
    private const double Disco = 0.5;
    private const double HappyFeet = 0.42;
    private const double ThePuffDance = 0.4;

    private readonly record struct Part(double Beats, double Beat, Func<double, DanceMoment> Move)
    {
        public TimeSpan Lasts => TimeSpan.FromSeconds(Beats * Beat);
    }

    private readonly Part[] _parts;

    public PuffDance(DanceKind kind)
    {
        _parts = kind switch
        {
            DanceKind.None => [],
            DanceKind.Small =>
            [
                new(8, Disco, DanceMoves.StepAndPoint), new(4, Disco, DanceMoves.Shimmy),
                new(2, Disco, DanceMoves.SpinRound), new(2, Disco, DanceMoves.HoldThePose),
            ],
            DanceKind.Big =>
            [
                new(12, HappyFeet, DanceMoves.Patter), new(1, HappyFeet, DanceMoves.GetReady),
                new(2, HappyFeet, DanceMoves.ClickTheHeels), new(1, HappyFeet, DanceMoves.Land),
            ],
            DanceKind.Finale =>
            [
                new(4, ThePuffDance, DanceMoves.Chatter), new(4, ThePuffDance, DanceMoves.Flap),
                new(4, ThePuffDance, DanceMoves.WiggleTheTail), new(4, ThePuffDance, DanceMoves.Clap),
                new(DanceMoves.ThrowsFor, ThePuffDance, DanceMoves.ThrowTheHat),
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a dance."),
        };
        ConfettiAt = kind switch
        {
            DanceKind.Big => [BeginningOf(DanceMoves.ClickTheHeels)],
            DanceKind.Finale => [TimeSpan.Zero],
            _ => [],
        };

        HasConfettiFalling = kind == DanceKind.Finale;

        if (_parts is [.., var last])
        {
            var pose = last.Move(last.Beats);
            _parts = [.. _parts, new(1, last.Beat, beat => pose * (1 - Eased(beat)))];
        }
    }

    public TimeSpan Duration => _parts.Aggregate(TimeSpan.Zero, (sum, part) => sum + part.Lasts);

    /// <summary>When Puff throws confetti, from the beginning of the dance.</summary>
    public IReadOnlyList<TimeSpan> ConfettiAt { get; }

    /// <summary>Whether it also falls from above for as long as the dance goes on.</summary>
    public bool HasConfettiFalling { get; }

    /// <summary>Before and after the dance it stands in its place.</summary>
    public DanceMoment At(TimeSpan since)
    {
        if (since < TimeSpan.Zero || since >= Duration)
            return default;

        var now = MeanAt(since);
        var before = MeanAt(since - WhatIsLooseComesAfter);
        return now with
        {
            LeftWing = before.LeftWing,
            RightWing = before.RightWing,
            HatLean = 0.9 * (before.Lean - now.Lean),
            HatSinks = 0.12 * (now.Above - before.Above) + 0.3 * now.Nod,
        };
    }

    private DanceMoment MeanAt(TimeSpan since)
    {
        var now = MoveAt(since);
        var sum = now;
        for (var i = 1; i < Instants; i++)
            sum += MoveAt(since - i * BetweenInstants);

        // Once round is where it began, but half of it is not.
        return (sum * (1.0 / Instants)) with { Spin = now.Spin, Somersault = now.Somersault, HatTurn = now.HatTurn };
    }

    private DanceMoment MoveAt(TimeSpan since)
    {
        foreach (var part in _parts)
        {
            if (since >= TimeSpan.Zero && since < part.Lasts)
                return part.Move(since.TotalSeconds / part.Beat);
            since -= part.Lasts;
        }

        return default;
    }

    private TimeSpan BeginningOf(Func<double, DanceMoment> move) =>
        _parts.TakeWhile(part => part.Move != move).Aggregate(TimeSpan.Zero, (sum, part) => sum + part.Lasts);

    private static double Eased(double part) => part * part * (3 - 2 * part);
}
