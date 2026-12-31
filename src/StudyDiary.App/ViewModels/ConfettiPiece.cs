// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>One piece of confetti at one moment, from where it was thrown.</summary>
/// <param name="Turn">How far it is turned, in degrees.</param>
/// <param name="Width">How much of its width shows as it tumbles, from 0 to 1.</param>
/// <param name="Strength">From 1 to 0, as it fades away.</param>
public readonly record struct ConfettiMoment(double X, double Y, double Turn, double Width, double Strength);

/// <summary>
/// A piece of the confetti for a review that has nothing left (DESIGN §10): it
/// shoots up, is slowed by the air and floats down.
/// </summary>
/// <param name="Begins">When it is thrown, from the beginning of the dance.</param>
/// <param name="Colour">Which of the colours it has, by number.</param>
/// <param name="Right">How fast it is thrown to the right, in points a second.</param>
/// <param name="Up">The same upwards.</param>
/// <param name="Falls">How fast it falls once the air has slowed it.</param>
/// <param name="Phase">How far into its tumbling it begins, in radians.</param>
public sealed record ConfettiPiece(
    TimeSpan Begins, int Colour, double Right, double Up, double Falls, double Phase)
{
    public const int Colours = 6;

    private const int PiecesInAThrow = 110;
    private const double AirPerSecond = 1.9;
    private const double Seconds = 4.4;
    private const double FadesFor = 1.2;

    /// <summary>How long after it was thrown the last is gone.</summary>
    public static TimeSpan Lasts => TimeSpan.FromSeconds(Seconds);

    /// <summary>Two throws: as the dance begins, and with the hat.</summary>
    public static IReadOnlyList<ConfettiPiece> Throw(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);

        TimeSpan[] throws = [TimeSpan.Zero, PuffDance.LastJump];
        return [.. throws.SelectMany(begins => Enumerable.Range(0, PiecesInAThrow).Select(number =>
        {
            // A fan upwards, with the most in the middle.
            var angle = (random.NextDouble() + random.NextDouble() - 1) * 1.45;
            var speed = 380 + 720 * random.NextDouble();
            return new ConfettiPiece(
                begins, number % Colours, speed * Math.Sin(angle), speed * Math.Cos(angle),
                Falls: 110 + 90 * random.NextDouble(), Phase: 2 * Math.PI * random.NextDouble());
        }))];
    }

    /// <summary>Null before it is thrown and once it is gone.</summary>
    public ConfettiMoment? At(TimeSpan since)
    {
        var seconds = (since - Begins).TotalSeconds;
        if (seconds is < 0 or >= Seconds)
            return null;

        // The air takes the same part of the speed in every moment.
        var way = (1 - Math.Exp(-AirPerSecond * seconds)) / AirPerSecond;
        var tumbling = Phase + 6 * seconds;
        return new(
            X: Right * way + 9 * Math.Sin(tumbling / 2),
            Y: Falls * seconds - (Up + Falls) * way,
            Turn: 40 * Math.Sin(tumbling / 3) + 50 * Phase,
            Width: 0.25 + 0.75 * Math.Abs(Math.Cos(tumbling)),
            Strength: Math.Min(1, (Seconds - seconds) / FadesFor));
    }
}
