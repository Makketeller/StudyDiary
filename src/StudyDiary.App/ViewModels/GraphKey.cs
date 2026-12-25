// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>A button that writes a part of a formula, for whoever does not know how it is typed.</summary>
/// <param name="Before">What it writes before what is selected.</param>
/// <param name="After">What it writes after it. The cursor goes between the two.</param>
public sealed record GraphKey(string Text, string Name, string Before, string After = "")
{
    private static readonly GraphKey Root = new("√", "Square root", "√(", ")");
    private static readonly GraphKey Exponential = new("eˣ", "Exponential", "exp(", ")");
    private static readonly GraphKey Logarithm = new("ln", "Natural logarithm", "ln(", ")");
    private static readonly GraphKey Sine = new("sin", "Sine", "sin(", ")");
    private static readonly GraphKey Cosine = new("cos", "Cosine", "cos(", ")");
    private static readonly GraphKey Tangent = new("tan", "Tangent", "tan(", ")");
    private static readonly GraphKey Pi = new("π", "Pi", "π");
    private static readonly GraphKey Size = new("|…|", "Without its sign", "|", "|");

    public static ImmutableArray<GraphKey> OfX { get; } =
    [
        new("x²", "x squared", "x²"), Root, Exponential, Logarithm, new("log", "Logarithm with base 10", "log(", ")"),
        Sine, Cosine, Tangent, Pi, Size with { Text = "|x|" },
    ];

    public static ImmutableArray<GraphKey> OfAngle { get; } =
    [
        new("θ", "The angle", "θ"), new("θ²", "The angle squared", "θ²"), Root, Exponential, Logarithm, Sine, Cosine, Tangent, Pi, Size,
    ];

    public static ImmutableArray<GraphKey> OfTime { get; } =
    [
        new("t", "The time", "t"), new("t²", "The time squared", "t²"), Root, Exponential, Logarithm, Sine, Cosine, Tangent, Pi, Size,
    ];

    public static ImmutableArray<GraphKey> OfXAndY { get; } =
    [
        new("x²", "x squared", "x²"), new("y²", "y squared", "y²"), new("r", "Distance from the middle", "√(x²+y²)"), Root, Exponential,
        Logarithm, Sine, Cosine, Pi, Size,
    ];
}
