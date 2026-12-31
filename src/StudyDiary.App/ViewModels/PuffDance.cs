// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>How Puff holds itself at one moment of a dance, in the measures it is drawn in.</summary>
public readonly record struct DanceMoment
{
    /// <summary>How far to the right of its place it is.</summary>
    public double Aside { get; init; }

    /// <summary>How high over the ground it is.</summary>
    public double Above { get; init; }

    /// <summary>How far it leans to the right, in degrees.</summary>
    public double Lean { get; init; }

    /// <summary>How far it is pressed together, from 0 to 1, as before a jump.</summary>
    public double Crouch { get; init; }

    /// <summary>How far it has spun on its feet, in radians. Halfway round its back shows.</summary>
    public double Spin { get; init; }

    /// <summary>How far it has gone head over heels, in degrees.</summary>
    public double Somersault { get; init; }

    /// <summary>How high its left wing is, from -1 for down to 1 for up.</summary>
    public double LeftWing { get; init; }

    public double RightWing { get; init; }

    /// <summary>How high over the head a thrown hat is.</summary>
    public double HatAbove { get; init; }

    /// <summary>How far the hat has turned in the air, in degrees.</summary>
    public double HatTurn { get; init; }
}

/// <summary>
/// Puff's dance at the end of a review (DESIGN §10), to a beat of its own. Nobody
/// waits for it: every button and key works meanwhile.
/// </summary>
public sealed class PuffDance
{
    private const double Beat = 0.42;

    // In beats: how long each part takes.
    private const double Sway = 4;
    private const double Hop = 1.5;
    private const double Twirl = 2;
    private const double Jump = 2.5;
    private const double Throw = 4;

    private const double WayAside = 20;

    private delegate DanceMoment Part(double beat, double length);

    private readonly IReadOnlyList<(double Length, Part Part)> _parts;

    public PuffDance(DanceKind kind)
    {
        (double, Part)[] big = [(Sway, Swaying), (Twirl, Twirling), (Sway, Swaying), (Jump, Jumping(62, wingbeats: 2))];
        _parts = kind switch
        {
            DanceKind.None => [],
            DanceKind.Small => [(Sway, Swaying), (Hop, Jumping(26, wingbeats: 1))],
            DanceKind.Big => big,
            DanceKind.Finale => [.. big, (Throw, ThrowingTheHat)],
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a dance."),
        };
    }

    public TimeSpan Duration => TimeSpan.FromSeconds(_parts.Sum(part => part.Length) * Beat);

    /// <summary>When a finale's last jump begins.</summary>
    public static TimeSpan LastJump => TimeSpan.FromSeconds((2 * Sway + Twirl + Jump) * Beat);

    /// <summary>Before and after the dance it stands in its place.</summary>
    public DanceMoment At(TimeSpan since)
    {
        var beat = since.TotalSeconds / Beat;
        foreach (var (length, part) in _parts)
        {
            if (beat >= 0 && beat < length)
                return part(beat, length);
            beat -= length;
        }

        return default;
    }

    // From one foot to the other, with the wing up on the side it leans from.
    private static DanceMoment Swaying(double beat, double length)
    {
        var side = Math.Sin(Math.PI * beat);
        return new()
        {
            Aside = WayAside * side,
            Above = 13 * Math.Abs(Math.Sin(2 * Math.PI * beat)),
            Lean = 9 * side,
            // Not in the first moment and the last, where it meets the other parts.
            Crouch = 0.5 * Math.Pow(Math.Cos(2 * Math.PI * beat), 2) * Math.Min(1, 5 * Math.Min(beat, length - beat)),
            LeftWing = -side,
            RightWing = side,
        };
    }

    private static DanceMoment Twirling(double beat, double length)
    {
        var part = beat / length;
        return new()
        {
            Spin = 2 * Math.PI * Eased(part),
            Above = 12 * Math.Sin(Math.PI * part),
            LeftWing = Math.Sin(Math.PI * part),
            RightWing = Math.Sin(Math.PI * part),
        };
    }

    // Down, up, and down again.
    private static Part Jumping(double height, int wingbeats) => (beat, length) =>
    {
        var (air, crouch) = Leap(beat / length);
        var wings = Math.Sin(2 * Math.PI * wingbeats * InTheAir(beat / length));
        return new()
        {
            Above = height * air,
            Crouch = crouch,
            LeftWing = wings,
            RightWing = wings,
        };
    };

    private static DanceMoment ThrowingTheHat(double beat, double length)
    {
        var part = beat / length;
        // It lands first, and stands under the hat when that comes down.
        var (air, crouch) = Leap(Math.Min(1, part / 0.75));
        var hat = Math.Clamp((part - 0.12) / 0.8, 0, 1);
        var wings = Math.Min(1, Math.Min(part / 0.12, (1 - part) / 0.25));
        return new()
        {
            Above = 70 * air,
            Crouch = crouch,
            Somersault = 360 * Eased(InTheAir(part / 0.75)),
            LeftWing = wings,
            RightWing = wings,
            // Over the ground rather than over Puff, which turns under it.
            HatAbove = 190 * 4 * hat * (1 - hat),
            HatTurn = 720 * hat,
        };
    }

    private const double LeavesTheGround = 0.2;
    private const double Lands = 0.85;

    // From 0 when a leap leaves the ground to 1 when it lands.
    private static double InTheAir(double part) => Math.Clamp((part - LeavesTheGround) / (Lands - LeavesTheGround), 0, 1);

    // How much of its height a leap has at this part of it, and how far Puff is
    // pressed together before and after.
    private static (double Air, double Crouch) Leap(double part)
    {
        var inTheAir = InTheAir(part);
        return inTheAir switch
        {
            0 => (0, Math.Sin(Math.PI * part / LeavesTheGround)),
            // Less than before the leap, since this goes by faster.
            1 => (0, 0.7 * Math.Max(0, Math.Sin(Math.PI * (part - Lands) / (1 - Lands)))),
            _ => (4 * inTheAir * (1 - inTheAir), 0),
        };
    }

    private static double Eased(double part) => part * part * (3 - 2 * part);
}
