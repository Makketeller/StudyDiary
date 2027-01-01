// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>Where one of Puff's feet is, from its place on the ground.</summary>
/// <param name="Turn">How far the toes point down on the right, in degrees.</param>
public readonly record struct DanceFoot(double Aside, double Above, double Turn)
{
    public static DanceFoot operator +(DanceFoot one, DanceFoot other) =>
        new(one.Aside + other.Aside, one.Above + other.Above, one.Turn + other.Turn);

    public static DanceFoot operator *(DanceFoot foot, double times) =>
        new(foot.Aside * times, foot.Above * times, foot.Turn * times);
}

/// <summary>
/// How Puff holds itself at one moment of a dance, in the measures it is drawn
/// in. Two can be added and one multiplied, as vectors can, so there is a mean of several.
/// </summary>
public readonly record struct DanceMoment
{
    /// <summary>How far to the right of its place all of it is.</summary>
    public double Aside { get; init; }

    /// <summary>How high over the ground its body is.</summary>
    public double Above { get; init; }

    /// <summary>How far to the right of its feet its body is.</summary>
    public double Hip { get; init; }

    /// <summary>How far it leans to the right, in degrees.</summary>
    public double Lean { get; init; }

    /// <summary>How far it is pressed together, about 1 before a jump, or stretched, below 0.</summary>
    public double Crouch { get; init; }

    /// <summary>How far to the right it looks, from -1 to 1.</summary>
    public double Facing { get; init; }

    /// <summary>How far down its face is.</summary>
    public double Nod { get; init; }

    /// <summary>How far its beak is open, from 0 to 1.</summary>
    public double Beak { get; init; }

    /// <summary>How far one of its eyes is open for a wink, from 0 to 1.</summary>
    public double Wink { get; init; }

    /// <summary>How far it has spun on its feet, in radians. Halfway round its back shows.</summary>
    public double Spin { get; init; }

    /// <summary>How far it has gone head over heels, in degrees.</summary>
    public double Somersault { get; init; }

    /// <summary>How far its left wing is raised over straight out, or lowered, in degrees.</summary>
    public double LeftWing { get; init; }

    public double RightWing { get; init; }

    public DanceFoot LeftFoot { get; init; }

    public DanceFoot RightFoot { get; init; }

    /// <summary>How far a hat leans more than its head, in degrees, since it comes after it.</summary>
    public double HatLean { get; init; }

    /// <summary>How far down on the head it sits, for the same reason.</summary>
    public double HatSinks { get; init; }

    /// <summary>How high over the head a thrown hat is.</summary>
    public double HatAbove { get; init; }

    /// <summary>How far the hat has turned in the air, in degrees.</summary>
    public double HatTurn { get; init; }

    public static DanceMoment operator +(DanceMoment one, DanceMoment other) => new()
    {
        Aside = one.Aside + other.Aside,
        Above = one.Above + other.Above,
        Hip = one.Hip + other.Hip,
        Lean = one.Lean + other.Lean,
        Crouch = one.Crouch + other.Crouch,
        Facing = one.Facing + other.Facing,
        Nod = one.Nod + other.Nod,
        Beak = one.Beak + other.Beak,
        Wink = one.Wink + other.Wink,
        Spin = one.Spin + other.Spin,
        Somersault = one.Somersault + other.Somersault,
        LeftWing = one.LeftWing + other.LeftWing,
        RightWing = one.RightWing + other.RightWing,
        LeftFoot = one.LeftFoot + other.LeftFoot,
        RightFoot = one.RightFoot + other.RightFoot,
        HatLean = one.HatLean + other.HatLean,
        HatSinks = one.HatSinks + other.HatSinks,
        HatAbove = one.HatAbove + other.HatAbove,
        HatTurn = one.HatTurn + other.HatTurn,
    };

    public static DanceMoment operator *(DanceMoment moment, double times) => new()
    {
        Aside = moment.Aside * times,
        Above = moment.Above * times,
        Hip = moment.Hip * times,
        Lean = moment.Lean * times,
        Crouch = moment.Crouch * times,
        Facing = moment.Facing * times,
        Nod = moment.Nod * times,
        Beak = moment.Beak * times,
        Wink = moment.Wink * times,
        Spin = moment.Spin * times,
        Somersault = moment.Somersault * times,
        LeftWing = moment.LeftWing * times,
        RightWing = moment.RightWing * times,
        LeftFoot = moment.LeftFoot * times,
        RightFoot = moment.RightFoot * times,
        HatLean = moment.HatLean * times,
        HatSinks = moment.HatSinks * times,
        HatAbove = moment.HatAbove * times,
        HatTurn = moment.HatTurn * times,
    };
}
