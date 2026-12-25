// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using System.Collections.Immutable;

namespace StudyDiary.App.ViewModels;

/// <summary>
/// What the graph sheet and the code in an entry need to know of a kind of
/// graph. As data, so that nothing else has to ask which kind it is.
/// </summary>
/// <param name="Name">On its button.</param>
/// <param name="Variables">What its formulas run over.</param>
/// <param name="First">The name of the first of these.</param>
/// <param name="Labels">What stands before each formula. Kinds with one label take several formulas of it.</param>
/// <param name="Keys">The same in the code of an entry.</param>
/// <param name="Hints">In a formula's box while it is empty.</param>
/// <param name="Fresh">What the sheet begins with.</param>
public sealed record GraphKindFacts(
    string Name,
    GraphVariables Variables,
    string First,
    ImmutableArray<string> Labels,
    ImmutableArray<string> Keys,
    ImmutableArray<string> Hints,
    Graph Fresh,
    ImmutableArray<GraphStart> Starts,
    ImmutableArray<GraphKey> Buttons)
{
    /// <summary>Whether it runs over a second one, which is always y.</summary>
    public bool HasSecond => Variables == GraphVariables.XAndY;

    /// <summary>Whether it takes two formulas that belong together.</summary>
    public bool IsPair => Labels.Length == 2;

    /// <summary>How many formulas it can have.</summary>
    public int Most => IsPair ? 2 : HasSecond ? 1 : Graph.MostCurves;

    public static GraphKindFacts Of(GraphKind kind) => All[kind];

    private static readonly GraphKindFacts Map = new(
        "2D map", GraphVariables.XAndY, "x", ["z"], ["z"], ["x² - y²"], Graph.Square(GraphKind.Map, "5"), GraphStart.Fields, GraphKey.OfXAndY);

    private static readonly Dictionary<GraphKind, GraphKindFacts> All = new()
    {
        [GraphKind.Curve] = new(
            "Curve", GraphVariables.X, "x", ["y"], ["y"], ["sin(x)/x"], new([], "-10", "10"), GraphStart.Curves, GraphKey.OfX),
        [GraphKind.Polar] = new(
            "Polar", GraphVariables.Angle, "θ", ["r"], ["r"], ["cos(3θ)"],
            new([], "0", "2π") { Kind = GraphKind.Polar }, GraphStart.Polars, GraphKey.OfAngle),
        [GraphKind.Path] = new(
            "Path", GraphVariables.Time, "t", ["x", "y"], ["x", "y"], ["cos(t)", "sin(t)"],
            new([], "0", "2π") { Kind = GraphKind.Path }, GraphStart.Paths, GraphKey.OfTime),
        [GraphKind.Map] = Map,
        // The same formula, seen in another way.
        [GraphKind.Surface] = Map with { Name = "3D surface", Fresh = Map.Fresh with { Kind = GraphKind.Surface } },
        // Not x and y in the code: a version that knows only curves would draw the y.
        [GraphKind.Vectors] = new(
            "Vectors", GraphVariables.XAndY, "x", ["x part", "y part"], ["u", "v"], ["-y", "x"],
            Graph.Square(GraphKind.Vectors, "2"), GraphStart.Vectors, GraphKey.OfXAndY),
    };
}
