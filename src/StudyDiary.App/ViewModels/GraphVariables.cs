// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>What a formula runs over. Any other letter in it stands for a number of its own.</summary>
public sealed class GraphVariables
{
    /// <summary>Nothing, for a number.</summary>
    public static GraphVariables None { get; } = new("nothing");

    public static GraphVariables X { get; } = new("x", "x");

    public static GraphVariables XAndY { get; } = new("x and y", "x", "y");

    /// <summary>The angle. Few keyboards have a θ, so a t will do.</summary>
    public static GraphVariables Angle { get; } = new("θ", "θφt");

    public static GraphVariables Time { get; } = new("t", "t");

    // The letters for the first variable, and those for the second.
    private readonly string[] _letters;

    private GraphVariables(string name, params string[] letters) => (Name, _letters) = (name, letters);

    /// <summary>As the user reads it.</summary>
    public string Name { get; }

    /// <summary>Which variable a letter is, from 0, or -1 for none.</summary>
    internal int IndexOf(char letter) => Array.FindIndex(_letters, letters => letters.Contains(letter));
}
