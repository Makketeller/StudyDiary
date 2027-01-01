// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What Puff's dances are put together of (DESIGN §10). Each says how Puff holds
/// itself so many beats into the move, and begins where it likes:
/// <see cref="PuffDance"/> takes Puff from one to the next.
/// </summary>
internal static class DanceMoves
{
    /// <summary>How many beats <see cref="ThrowTheHat"/> takes.</summary>
    public const double ThrowsFor = 5;

    // Disco. A step to the side every other beat, the wing on that side up and
    // the eyes on it, and then the other foot comes after.
    public static DanceMoment StepAndPoint(double beat)
    {
        var (number, part) = ((int)(beat / 2), beat / 2 % 1);
        var side = number % 2 == 0 ? 1 : -1;
        var from = number == 0 ? 0 : -side;
        var body = Between(from, side, Eased(2.6 * part));
        var wings = Snapped(1.6 * part);
        var pointing = Between(number == 0 ? 0 : -46, 54, wings);
        var resting = Between(number == 0 ? 0 : 54, -46, wings);
        var steps = new DanceFoot(15 * body + 7 * side * Arc(1.2 * part), 12 * Arc(2.4 * part), 0);
        var follows = new DanceFoot(
            15 * Between(from, side, Eased(3.4 * (part - 0.5))), 10 * Arc(2.6 * (part - 0.5)), 0);
        var down = Math.Pow(Math.Cos(Math.PI * beat), 2);
        return new()
        {
            Hip = 17 * body,
            Lean = 8 * body,
            Above = 5 * (1 - down),
            Crouch = 0.55 * down - 0.12,
            Facing = 0.75 * body,
            Nod = -4 * wings,
            LeftWing = side > 0 ? resting : pointing,
            RightWing = side > 0 ? pointing : resting,
            LeftFoot = side > 0 ? follows : steps,
            RightFoot = side > 0 ? steps : follows,
        };
    }

    // Down to the ground and up, with the shoulders going.
    public static DanceMoment Shimmy(double beat)
    {
        var low = Arc(beat / 4);
        var side = Math.Sin(2 * Math.PI * beat);
        return new()
        {
            Hip = 7 * side,
            Lean = 3 * side,
            Crouch = 0.35 + 0.85 * low,
            Nod = 3 * low,
            LeftWing = 8 + 24 * side,
            RightWing = 8 - 24 * side,
            LeftFoot = new(-6 * low, 0, 0),
            RightFoot = new(6 * low, 0, 0),
        };
    }

    // Twice round, after a little the other way.
    public static DanceMoment SpinRound(double beat)
    {
        var part = beat / 2;
        var back = Arc(part / 0.2);
        var round = Math.Clamp((part - 0.16) / 0.7, 0, 1);
        var above = 14 * Arc(round);
        var wings = Between(8, -25, Eased(3 * round));
        return new()
        {
            Spin = 4 * Math.PI * Eased(round) - 0.35 * back,
            Above = above,
            Crouch = 0.5 * back - 0.25 * Arc(round),
            LeftWing = wings,
            RightWing = wings,
            LeftFoot = new(0, above, 0),
            RightFoot = new(0, above, 0),
        };
    }

    // One foot out, one wing up, and a wink.
    public static DanceMoment HoldThePose(double beat)
    {
        var there = Snapped(1.1 * beat);
        return new()
        {
            Hip = -8 * there,
            Lean = -9 * there,
            Crouch = 0.35 * (1 - there),
            Facing = 0.7 * there,
            Nod = -5 * there,
            Wink = 1,
            LeftWing = Between(-25, -48, there),
            RightWing = Between(-25, 58, there),
            RightFoot = new(20 * there, 0, 18 * there),
        };
    }

    // Happy feet. They patter twice a beat while Puff goes to the right, to the
    // left and back to its place.
    public static DanceMoment Patter(double beat)
    {
        double[] places = [0, 1, -1, 0];
        var (number, part) = ((int)(beat / 4), beat / 4 % 1);
        var (from, to) = (places[number], places[number + 1]);
        var speed = (to - from) * Arc(part);
        var shaking = Math.Sin(2 * Math.PI * beat);
        var lifted = Arc(2 * beat % 1);
        var left = (int)(2 * beat) % 2 == 0 ? lifted : 0;
        var right = lifted - left;
        return new()
        {
            Aside = 46 * Between(from, to, Eased(part)),
            Hip = 3 * shaking,
            Above = 2.5 * lifted,
            Lean = -6 * speed + 2.2 * shaking,
            Crouch = 0.22 - 0.2 * lifted,
            Facing = 0.55 * Math.Clamp(1.4 * speed, -1, 1),
            LeftWing = -26 + 7 * Math.Sin(4 * Math.PI * beat),
            RightWing = -26 - 7 * Math.Sin(4 * Math.PI * beat),
            LeftFoot = new(-2, 15 * left, -16 * left),
            RightFoot = new(2, 15 * right, 16 * right),
        };
    }

    public static DanceMoment GetReady(double beat)
    {
        var wings = -26 - 24 * Eased(beat);
        return new() { Crouch = 1.25 * Eased(1.3 * beat), LeftWing = wings, RightWing = wings };
    }

    // Up, with both feet out to one side, where they meet twice.
    public static DanceMoment ClickTheHeels(double beat)
    {
        var part = beat / 2;
        var above = 66 * 4 * part * (1 - part);
        var tilted = Arc(part);
        var outwards = Arc((part - 0.15) / 0.7);
        var meeting = Math.Abs(Math.Sin(2 * Math.PI * Math.Clamp((part - 0.25) / 0.5, 0, 1)));
        var wings = Between(-50, 50, Eased(4 * part)) - 30 * Eased(4 * (part - 0.75));
        return new()
        {
            Above = above,
            Lean = 15 * tilted,
            Crouch = -0.5 * Math.Abs(1 - 2 * part),
            Facing = 0.6 * tilted,
            LeftWing = wings,
            RightWing = wings,
            LeftFoot = new((-18 - 6 * meeting) * outwards, above + 12 * outwards, 24 * outwards),
            RightFoot = new((-32 + 6 * meeting) * outwards, above + 16 * outwards, 24 * outwards),
        };
    }

    public static DanceMoment Land(double beat)
    {
        var there = Snapped(beat);
        return new()
        {
            Crouch = 1.1 * Swinging(beat, slowing: 4),
            Nod = -4 * there,
            LeftWing = Between(20, 52, there),
            RightWing = Between(20, 52, there),
        };
    }

    // The Puff dance. The beak opens and shuts, first to one side and then to the other.
    public static DanceMoment Chatter(double beat)
    {
        var (number, part) = ((int)beat, beat % 1);
        var side = number % 2 == 0 ? -1 : 1;
        var toTheSide = Between(number == 0 ? 0 : -side, side, Eased(3 * part));
        var open = Arc(1.5 * part);
        return new()
        {
            Lean = 3 * toTheSide,
            Facing = 0.45 * toTheSide,
            Crouch = 0.35 * (1 - Arc(part)),
            Nod = -5 * open,
            Beak = open,
            LeftWing = 18 + 12 * open,
            RightWing = 18 + 12 * open,
        };
    }

    public static DanceMoment Flap(double beat)
    {
        var up = Math.Pow(Arc(beat % 1), 0.8);
        return new()
        {
            Above = 5 * up,
            Crouch = 0.5 - 0.65 * up,
            LeftWing = Between(-50, 38, up),
            RightWing = Between(-50, 38, up),
        };
    }

    // All the way down to the ground and up again.
    public static DanceMoment WiggleTheTail(double beat)
    {
        var low = Arc(beat / 4);
        var side = Math.Sin(2 * Math.PI * beat);
        return new()
        {
            Hip = 16 * side * (0.4 + 0.6 * low),
            Lean = -8 * side,
            Crouch = 0.25 + 0.95 * low,
            Facing = -0.35 * side,
            LeftWing = -20 + 16 * side,
            RightWing = -20 - 16 * side,
        };
    }

    // Over the head, with a hop for each.
    public static DanceMoment Clap(double beat)
    {
        var part = beat % 1;
        var apart = Arc((part - 0.05) / 0.9);
        var (above, crouch) = Leap(part, height: 26, leaves: 0.28);
        return new()
        {
            Above = above,
            Crouch = crouch,
            LeftWing = Between(52, 8, apart),
            RightWing = Between(52, 8, apart),
            LeftFoot = new(-4 * apart, 0.9 * above, 0),
            RightFoot = new(4 * apart, 0.9 * above, 0),
        };
    }

    public static DanceMoment ThrowTheHat(double beat)
    {
        const double leaves = 0.9;
        const double lands = 3.4;

        if (beat < leaves)
        {
            var down = Eased(beat / leaves);
            return new() { Crouch = 1.3 * down, LeftWing = -50 * down, RightWing = -50 * down };
        }

        // It lands first, and stands under the hat when that comes down.
        var hat = Math.Clamp((beat - leaves) / (ThrowsFor - 0.4 - leaves), 0, 1);
        var thrown = new DanceMoment { HatAbove = 230 * 4 * hat * (1 - hat), HatTurn = 720 * hat };
        if (beat < lands)
        {
            var part = (beat - leaves) / (lands - leaves);
            var (above, tucked) = (84 * 4 * part * (1 - part), Arc(part));
            return thrown with
            {
                Above = above,
                Crouch = -0.5 * Math.Abs(1 - 2 * part),
                Somersault = 360 * Eased((part - 0.1) / 0.8),
                LeftWing = Between(-50, 45, Eased(4 * part)),
                RightWing = Between(-50, 45, Eased(4 * part)),
                LeftFoot = new(-6 * tucked, above + 8 * tucked, -16 * tucked),
                RightFoot = new(6 * tucked, above + 8 * tucked, 16 * tucked),
            };
        }

        // It gives way, and swings back.
        var since = (beat - lands) / (ThrowsFor - lands);
        return thrown with
        {
            Crouch = 1.15 * Swinging(since, slowing: 3.4),
            LeftWing = 45,
            RightWing = 45,
        };
    }

    // How high a hop is at this part of it, and how far Puff is pressed together
    // before it, or stretched by the speed.
    private static (double Above, double Crouch) Leap(double part, double height, double leaves)
    {
        if (part < leaves)
            return (0, 0.9 * Arc(part / leaves));

        var inTheAir = (part - leaves) / (1 - leaves);
        return (height * 4 * inTheAir * (1 - inTheAir), -0.55 * Math.Pow(Math.Abs(1 - 2 * inTheAir), 1.5));
    }

    // From 1 to both sides of 0, less and less.
    private static double Swinging(double part, double slowing) => Math.Exp(-slowing * part) * Math.Cos(9 * part);

    // Quickly to 1 and a little too far, as an arm that is thrown out.
    private static double Snapped(double part) => part <= 0 ? 0 : 1 - Swinging(part, slowing: 7);

    // From 0 to 1 and back.
    private static double Arc(double part) => Math.Sin(Math.PI * Math.Clamp(part, 0, 1));

    private static double Eased(double part)
    {
        var within = Math.Clamp(part, 0, 1);
        return within * within * (3 - 2 * within);
    }

    private static double Between(double from, double to, double part) => from + (to - from) * part;
}
