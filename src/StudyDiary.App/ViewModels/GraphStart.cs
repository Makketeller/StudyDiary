// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>A ready-made graph, of those people draw most.</summary>
public sealed record GraphStart(string Name, Graph Graph)
{
    public static ImmutableArray<GraphStart> Curves { get; } =
    [
        new("Sine wave", new(["sin(x)"], "-10", "10")),
        new("Bell curve", new(["exp(-x²)"], "-3", "3")),
        new("Single slit", new(["sin(x)/x"], "-15", "15")),
        new("Decay", new(["exp(-a x)"], "0", "5") { Letters = [new('a', "1")] }),
        new("Resonance", new(["1/√((1-x²)²+(a x)²)"], "0", "3") { Letters = [new('a', "0.3")] }),
        new("Parabola", new(["x²"], "-3", "3")),
    ];

    public static ImmutableArray<GraphStart> Polars { get; } =
    [
        Polar("Three leaves", "cos(3θ)"),
        Polar("Heart", "1 - sin(θ)"),
        Polar("Spiral", "θ", to: "6π"),
        Polar("Comet", "1/(1 + a cos(θ))", a: "0.6"),
        Polar("Two antennas", "cos(a cos(θ))", a: "3.15"),
        Polar("Flower", "1 + a sin(8θ)", a: "0.3"),
    ];

    public static ImmutableArray<GraphStart> Paths { get; } =
    [
        Path("Tuning forks", "sin(3t)", "sin(2t)", "2π"),
        Path("Rolling wheel", "t - sin(t)", "1 - cos(t)", "6π"),
        Path("Dying swing", "exp(-a t) cos(t)", "-exp(-a t) sin(t)", "30", a: "0.1"),
        Path("Mars from Earth", "1.52 cos(t/1.88) - cos(t)", "1.52 sin(t/1.88) - sin(t)", "48"),
        Path("Throw", "a t", "5t - 4.9t²", "1.02", a: "3"),
        Path("Gear", "5cos(t) - cos(5t)", "5sin(t) - sin(5t)", "2π"),
    ];

    /// <summary>For a map and for a surface.</summary>
    public static ImmutableArray<GraphStart> Fields { get; } =
    [
        Field("Two charges", "3", "1/√((x-1)²+y²+0.1) - 1/√((x+1)²+y²+0.1)"),
        Field("Square opening", "7", "(sin(x)/x)² (sin(y)/y)²"),
        Field("Two waves", "10", "sin(a √((x-3)²+y²)) + sin(a √((x+3)²+y²))", a: "2"),
        Field("Mexican hat", "1.2", "(x²+y²)² - a (x²+y²)", a: "2.5"),
        Field("Saddle", "2", "x² - y²"),
        Field("Hill", "2.5", "exp(-x²-y²)"),
    ];

    public static ImmutableArray<GraphStart> Vectors { get; } =
    [
        Vector("One charge", "2", "x/(x²+y²+0.1)^1.5", "y/(x²+y²+0.1)^1.5"),
        Vector("Two charges", "2.5",
            "(x-1)/((x-1)²+y²+0.1)^1.5 - (x+1)/((x+1)²+y²+0.1)^1.5", "y/((x-1)²+y²+0.1)^1.5 - y/((x+1)²+y²+0.1)^1.5"),
        Vector("Around a wire", "2", "-y/(x²+y²+0.1)", "x/(x²+y²+0.1)"),
        Vector("Pendulum", "5", "y", "-sin(x) - a y", a: "0"),
        Vector("Drain", "2", "-y - a x", "x - a y", a: "0.5"),
        Vector("Stretching", "2", "x", "-y"),
    ];

    private static GraphStart Polar(string name, string formula, string to = "2π", string? a = null) =>
        new(name, new([formula], "0", to) { Kind = GraphKind.Polar, Letters = Letter(a) });

    private static GraphStart Path(string name, string x, string y, string to, string? a = null) =>
        new(name, new([x, y], "0", to) { Kind = GraphKind.Path, Letters = Letter(a) });

    private static GraphStart Field(string name, string far, string formula, string? a = null) =>
        new(name, ViewModels.Graph.Square(GraphKind.Map, far, formula) with { Letters = Letter(a) });

    private static GraphStart Vector(string name, string far, string x, string y, string? a = null) =>
        new(name, ViewModels.Graph.Square(GraphKind.Vectors, far, x, y) with { Letters = Letter(a) });

    private static ImmutableArray<GraphLetter> Letter(string? a) => a is null ? [] : [new('a', a)];
}
