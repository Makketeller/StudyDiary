// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>How Puff holds itself on the way from one day to another.</summary>
/// <param name="Turn">Which way it is turned: -1 is left, 0 towards the reader and 1 right.</param>
/// <param name="Step">How far into its steps it is, in radians. Two steps are a whole turn.</param>
/// <param name="Walking">From 0, on both feet, to 1, in full stride.</param>
/// <param name="Flying">The same in the air.</param>
/// <param name="Beat">How far into the beats of its wings it is, in radians.</param>
public readonly record struct PuffStride(double Turn, double Step, double Walking, double Flying, double Beat);

/// <summary>One moment of the way.</summary>
/// <param name="Place">How far along the lane Puff is.</param>
/// <param name="Camera">What place is in the middle of the page. It lags behind a little.</param>
/// <param name="Above">How high over the lane Puff is.</param>
public readonly record struct WalkMoment(double Place, double Camera, double Above, PuffStride Stride)
{
    public static WalkMoment StandingAt(double place) => new(place, place, 0, default);
}

/// <summary>
/// Puff's way along memory lane (DESIGN §5): on foot to a day close by, and on
/// its wings to one further off. Nobody waits for it, since the page shows the
/// day at once. Lengths are in the lane's own measure (<see cref="Lane"/>).
/// </summary>
public sealed class PuffWalk
{
    private const double FurthestOnFoot = 2.2 * Lane.BetweenStones;
    private const double Stride = 20;
    private const double HeightOfFlight = 78;
    private const double Lag = 60;
    // Still so high that it lands rather than walks.
    private const double InTheAir = 8;
    private const double BeatsWings = 46;

    private readonly WalkMoment _from;
    private readonly double _to;
    private readonly bool _isFlying;

    /// <param name="from">Where Puff is, which can be in the middle of another way.</param>
    public PuffWalk(WalkMoment from, double to)
    {
        _from = from;
        _to = to;
        var distance = Math.Abs(to - from.Place);
        _isFlying = distance > FurthestOnFoot || from.Above > InTheAir;
        Duration = TimeSpan.FromMilliseconds(_isFlying ? 1900 : 500 + 4.6 * distance);
    }

    public TimeSpan Duration { get; }

    public WalkMoment At(TimeSpan since)
    {
        var part = Math.Clamp(since / Duration, 0, 1);
        if (part == 1)
            return WalkMoment.StandingAt(_to);

        var eased = part * part * (3 - 2 * part);
        var way = _to - _from.Place;
        // Feet keep nearly the same pace all the way.
        var place = _from.Place + way * (_isFlying ? eased : 0.45 * part + 0.55 * eased);
        var direction = Math.Sign(way);
        // It turns, and sets off, within the first and the last eighth.
        var going = Math.Min(1, Math.Min(part, 1 - part) / 0.12);
        var arc = Math.Sin(Math.PI * part);

        return new(
            place,
            place - direction * Lag * arc - (_from.Place - _from.Camera) * (1 - eased),
            (_isFlying ? HeightOfFlight * arc : 0) + _from.Above * (1 - eased),
            new(
                Turn: direction * going,
                Step: (place - _from.Place) / Stride,
                Walking: _isFlying ? 0 : going,
                Flying: _isFlying ? going : 0,
                Beat: part * BeatsWings));
    }
}
