// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>A graph as it was asked for: its formulas and what stands around them, all as typed.</summary>
/// <param name="From">Where x begins, or θ or t. A number that may be written as "-2π".</param>
/// <param name="Across">The name of the axis across, or nothing.</param>
/// <param name="Up">The name of the axis going up, or on a surface of the one going back, or nothing.</param>
public sealed record Graph(ImmutableArray<string> Formulas, string From, string To, string Across = "", string Up = "")
{
    /// <summary>More curves than this in one graph are hard to tell apart.</summary>
    public const int MostCurves = 3;

    /// <summary>From where a surface is seen at first, in degrees.</summary>
    public const int FirstTurn = 36, FirstTilt = 32;

    public GraphKind Kind { get; init; }

    /// <summary>Where y begins, for the kinds that run over x and y. Else nothing.</summary>
    public string FromY { get; init; } = "";

    public string ToY { get; init; } = "";

    /// <summary>The name of the height or of the colours, or nothing.</summary>
    public string Third { get; init; } = "";

    /// <summary>What the letters in the formulas stand for.</summary>
    public ImmutableArray<GraphLetter> Letters { get; init; } = [];

    /// <summary>Whether the axis across goes by powers of ten.</summary>
    public bool IsLogAcross { get; init; }

    public bool IsLogUp { get; init; }

    /// <summary>Whether a map has lines through its places of the same height.</summary>
    public bool HasContours { get; init; } = true;

    /// <summary>How far a surface is turned, in degrees.</summary>
    public int Turn { get; init; } = FirstTurn;

    /// <summary>How far a surface is seen from above, in degrees.</summary>
    public int Tilt { get; init; } = FirstTilt;

    /// <summary>One over x and y, as far to every side of the middle.</summary>
    internal static Graph Square(GraphKind kind, string far, params string[] formulas) =>
        new([.. formulas], "-" + far, far) { Kind = kind, FromY = "-" + far, ToY = far };
}

/// <summary>What a graph draws of its formulas.</summary>
public enum GraphKind
{
    /// <summary>y for every x.</summary>
    Curve,

    /// <summary>A distance from the middle for every angle.</summary>
    Polar,

    /// <summary>Where something is, x and y, as time goes.</summary>
    Path,

    /// <summary>A height for every x and y, as a colour.</summary>
    Map,

    /// <summary>The same as a landscape that can be turned.</summary>
    Surface,

    /// <summary>A direction and a strength for every x and y.</summary>
    Vectors,

    /// <summary>One that only a later version of the app can draw.</summary>
    Unknown,
}

/// <summary>A letter in a formula, and the number it stands for, as typed.</summary>
public readonly record struct GraphLetter(char Name, string Value);
